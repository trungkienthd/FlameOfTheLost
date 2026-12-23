using System;
using UnityEngine;

namespace FlameOfTheLost
{
    [DisallowMultipleComponent]
    public sealed class CharacterRebirthController : CharacterConfiguredBehaviourBase<CharacterRebirthConfig>,
        IStatusEffectFlagConsumer,
        ICharacterRefreshable,
        ICharacterDeathDisableable
    {
        // --- References ---
        private CharacterResourcesController ResourcesController => this.CharacterRootController?.ResourcesController;
        private HPController HPController => this.ResourcesController?.HP;
        private Rigidbody2D Rigidbody2D => this.CharacterRootController?.Rigidbody2D;

        // --- Data / Config ---
        public CharacterRebirthConfig RebirthConfig => this.Config;

        // --- Runtime ---
        //  1. Status Effect Capability
        [Header("Runtime - Status Effect Flags")]
        [SerializeField] private bool _isRebirthEnabled;
        public bool IsRebirthEnabled
        {
            get => _isRebirthEnabled;
            private set => _isRebirthEnabled = value;
        }

        //  2. Rebirth Count
        [Header("Runtime - Rebirth")]
        [SerializeField] private int _rebirthCount;
        public int RebirthCount => _rebirthCount;

        //  3. Phase Timing
        [SerializeField] private float _phaseStartTime;
        [SerializeField] private float _phaseEndTime;
        public float PhaseStartTime => _phaseStartTime;
        public float PhaseEndTime => _phaseEndTime;

        //  4. Life State
        public bool IsPreRebirthing => this.HPController != null && this.HPController.IsPreRebirthing;
        public bool IsRebirthing => this.HPController != null && this.HPController.IsRebirthing;
        public bool IsInRebirthProcess => this.IsPreRebirthing || this.IsRebirthing;

        public CharacterRebirthPhase RebirthPhase
        {
            get
            {
                if (this.IsPreRebirthing) return CharacterRebirthPhase.PreRebirth;

                if (this.IsRebirthing) return CharacterRebirthPhase.Rebirth;

                return CharacterRebirthPhase.None;
            }
        }

        //  5. Phase Progress
        public float PhaseRemainingDuration => this.IsInRebirthProcess
            ? Mathf.Max(0f, this.PhaseEndTime - Time.time)
            : 0f;

        public float PhaseProgress
        {
            get
            {
                if (!this.IsInRebirthProcess) return 0f;

                float duration = this.PhaseEndTime - this.PhaseStartTime;
                if (duration <= 0f) return 1f;

                return Mathf.Clamp01((Time.time - this.PhaseStartTime) / duration);
            }
        }

        //  6. Attempt Runtime
        private CharacterDeathCauseEntry _initialDeathCause;
        private uint _attemptVersion;

        // --- Events ---
        public event Action OnPreRebirthStarted;
        public event Action OnRebirthStarted;
        public event Action OnRebirthCompleted;
        public event Action<CharacterDeathCauseEntry> OnRebirthInterrupted;

        public event Action<bool> OnRebirthCapabilityChanged;

        // --- Unity Callbacks ---
        private void Update()
        {
            if (!this.IsInRebirthProcess) return;

            if (this.HPController.IsRebirthRefreshInProgress) return;

            if (Time.time < this.PhaseEndTime) return;

            if (this.IsPreRebirthing)
            {
                this.BeginRebirth();
                return;
            }

            if (this.IsRebirthing)
            {
                this.CompleteRebirth();
            }
        }

        // --- Public APIs ---
        // 1. Eligibility
        public bool CanBeginRebirth()
        {
            if (!this.isActiveAndEnabled) return false;

            if (!this.IsRebirthEnabled) return false;

            if (this.CharacterRootController == null) return false;

            if (this.RebirthConfig == null) return false;

            if (this.HPController == null) return false;

            if (this.HPController.IsIncapacitated || this.HPController.IsDeathDisabled) return false;

            return this.RebirthConfig.CanRebirth(this.RebirthCount);
        }

        // 2. Begin Pre-Rebirth
        internal void BeginPreRebirth(CharacterDeathCauseEntry initialDeathCause)
        {
            // HPLifeStateHandler establishes PreRebirthing before invoking this method.

            if (!this.IsPreRebirthing) return;

            if (this.RebirthConfig == null)
            {
                this.HPController?.Kill(initialDeathCause);
                return;
            }

            unchecked
            {
                _attemptVersion++;
            }

            uint attemptVersion = _attemptVersion;

            _rebirthCount++;
            _initialDeathCause = initialDeathCause;

            this.StartPhase(this.RebirthConfig.PreRebirthDuration);

            // Suspend character systems only once.
            CharacterIncapacitationUtility.SuspendCharacterSystems(this.CharacterRootController);

            if (!this.IsActiveAttempt(attemptVersion)) return;

            this.StopPhysicalMovement();

            if (!this.IsActiveAttempt(attemptVersion)) return;

            this.OnPreRebirthStarted?.Invoke();
        }

        // 3. Begin Protected Rebirth
        private void BeginRebirth()
        {
            if (!this.IsPreRebirthing) return;

            if (this.RebirthConfig == null || this.HPController == null)
            {
                this.HPController?.Kill(_initialDeathCause);
                return;
            }

            uint attemptVersion = _attemptVersion;

            this.StartPhase(this.RebirthConfig.RebirthDuration);

            // HP remains the authoritative Life State owner.
            if (!this.HPController.TryEnterRebirth())
            {
                if (this.IsActiveAttempt(attemptVersion))
                {
                    this.HPController.Kill(_initialDeathCause);
                }

                return;
            }

            if (!this.IsActiveAttempt(attemptVersion)) return;

            if (!this.IsRebirthing) return;

            this.StopPhysicalMovement();

            this.OnRebirthStarted?.Invoke();
        }

        // 4. Rebirth Interruption
        public void NotifyRebirthInterrupted(CharacterDeathCauseEntry deathCause)
        {
            this.ResetRebirthRuntime(resetCount: false);

            this.OnRebirthInterrupted?.Invoke(deathCause);
        }

        // 5. IStatusEffectFlagConsumer
        public void SetStatusEffectFlag(StatusEffectFlagTarget flagType, bool value)
        {
            if (flagType != StatusEffectFlagTarget.EnableRebirth) return;

            if (this.IsRebirthEnabled == value) return;

            this.IsRebirthEnabled = value;

            this.OnRebirthCapabilityChanged?.Invoke(value);
        }

        // 6. ICharacterRefreshable
        public int RefreshmentConfigurePriority => 5;
        public void RefreshCharacter(CharacterRefreshContext context)
        {
            // Preserve the current attempt during its own completion refreshment.
            if (context.RefreshOrigin == CharacterRefreshOrigin.Rebirth && this.HPController != null && this.HPController.IsRebirthRefreshInProgress) return;

            this.ResetRebirthRuntime(resetCount: context.RefreshOrigin != CharacterRefreshOrigin.Rebirth);

            // EnableRebirth remains owned by Status Effects.
        }

        // 7. ICharacterDeathDisableable
        public int DeathDisablePriority => 20;
        public void DisableAfterCharacterDeath(CharacterDeathContext context)
        {
            this.ResetRebirthRuntime(resetCount: false);
        }

        // --- Helpers ---
        // 1. Complete Rebirth
        private void CompleteRebirth()
        {
            if (!this.IsRebirthing) return;

            HPController hp = this.HPController;
            if (hp == null) return;

            CharacterDeathCauseEntry initialDeathCause = _initialDeathCause;

            uint attemptVersion = _attemptVersion;

            if (!hp.TryBeginRebirthRefresh()) return;

            bool refreshSucceeded = false;

            try
            {
                refreshSucceeded = CharacterRefreshUtility.RefreshCharacterInPlace(this.CharacterRootController, CharacterRefreshOrigin.Rebirth);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
            finally
            {
                if (hp != null)
                {
                    hp.EndRebirthRefresh();
                }
            }

            if (hp == null) return;

            if (!refreshSucceeded || !hp.IsAlive || hp.CurrentValue <= 0)
            {
                if (!hp.IsDead)
                {
                    hp.Kill(initialDeathCause);
                }

                return;
            }

            if (_attemptVersion != attemptVersion) return;

            this.ResetRebirthRuntime(resetCount: false);

            uint completedVersion = _attemptVersion;

            // All refreshable systems have now been restored.
            CharacterIncapacitationUtility.ResumeCharacterSystems(this.CharacterRootController);

            if (_attemptVersion != completedVersion || !hp.IsAlive) return;

            // Publish Alive only after the complete refresh.
            hp.PublishLifeStateChanged();

            if (_attemptVersion != completedVersion || !hp.IsAlive) return;

            this.OnRebirthCompleted?.Invoke();
        }

        // 2. Timing
        private void StartPhase(float duration)
        {
            _phaseStartTime = Time.time;
            _phaseEndTime = _phaseStartTime + Mathf.Max(0.05f, duration);
        }

        // 3. Attempt Validation
        private bool IsActiveAttempt(uint attemptVersion)
        {
            return _attemptVersion == attemptVersion && this.IsInRebirthProcess;
        }

        // 4. Physical Cleanup
        private void StopPhysicalMovement()
        {
            if (this.Rigidbody2D == null) return;

            this.Rigidbody2D.linearVelocity = Vector2.zero;
            this.Rigidbody2D.angularVelocity = 0f;
        }

        // 5. Reset Runtime
        private void ResetRebirthRuntime(bool resetCount)
        {
            unchecked
            {
                _attemptVersion++;
            }

            _phaseStartTime = 0f;
            _phaseEndTime = 0f;
            _initialDeathCause = null;

            if (resetCount)
            {
                _rebirthCount = 0;
            }
        }
    }
}