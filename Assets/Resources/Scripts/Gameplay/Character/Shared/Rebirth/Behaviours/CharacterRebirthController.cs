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
        private CharacterAIRootController CharacterAIRootController => this.CharacterRootController as CharacterAIRootController;

        private HPController HPController => this.CharacterRootController != null
            ? this.CharacterRootController.HPController
            : null;
        private FPController FPController => this.CharacterRootController != null
            ? this.CharacterRootController.FPController
            : null;
        private StaminaController StaminaController => this.CharacterRootController != null
            ? this.CharacterRootController.StaminaController
            : null;

        private Rigidbody2D Rigidbody2D => this.CharacterRootController != null
            ? this.CharacterRootController.Rigidbody2D
            : null;

        // --- Data / Config ---
        public CharacterRebirthConfig RebirthConfig => this.Config;

        // --- Runtime ---
        // 1. Status Effect Capability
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

        //  3. Rebirth Timing
        [SerializeField] private float _rebirthStartTime;
        [SerializeField] private float _rebirthEndTime;
        public float RebirthStartTime => _rebirthStartTime;
        public float RebirthEndTime => _rebirthEndTime;

        public bool IsRebirthing => this.HPController != null && this.HPController.IsRebirthing;
        public float RebirthRemainingDuration => this.IsRebirthing
            ? Mathf.Max(0f, this.RebirthEndTime - Time.time)
            : 0f;

        public float RebirthProgress
        {
            get
            {
                if (!this.IsRebirthing) return 0f;

                float duration = this.RebirthEndTime - this.RebirthStartTime;

                if (duration <= 0f) return 1f;

                return Mathf.Clamp01((Time.time - this.RebirthStartTime) / duration);
            }
        }

        //  4. Initial Death Cause
        private CharacterDeathCauseEntry _initialDeathCause;

        //  5. Attempt Version
        private uint _attemptVersion;

        // --- Events ---
        public event Action OnRebirthStarted;
        public event Action OnRebirthCompleted;
        public event Action<CharacterDeathCauseEntry> OnRebirthInterrupted;
        public event Action<bool> OnRebirthCapabilityChanged;

        // --- Unity Callbacks ---
        private void Update()
        {
            if (!this.IsRebirthing) return;
            if (Time.time < this.RebirthEndTime) return;

            this.CompleteRebirth();
        }

        // --- Public APIs ---
        //  1. Eligibility
        public bool CanBeginRebirth()
        {
            if (!this.isActiveAndEnabled) return false;

            if (!this.IsRebirthEnabled) return false;

            if (this.CharacterRootController == null) return false;

            if (this.RebirthConfig == null) return false;

            if (this.HPController == null) return false;
            if (!this.HPController.IsAlive || this.HPController.IsDeathDisabled) return false;

            return this.RebirthConfig.CanRebirth(this.RebirthCount);
        }

        //  2. Begin Rebirth
        public void BeginRebirth(CharacterDeathCauseEntry initialDeathCause)
        {
            // HPController establishes Rebirthing before invoking this method.
            if (!this.IsRebirthing) return;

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

            _rebirthStartTime = Time.time;

            _rebirthEndTime = Time.time + this.RebirthConfig.RebirthDuration;

            CharacterIncapacitationUtility.SuspendCharacterSystems(this.CharacterRootController);

            if (!this.IsActiveAttempt(attemptVersion)) return;

            this.StopPhysicalMovement();

            if (!this.IsActiveAttempt(attemptVersion)) return;

            this.OnRebirthStarted?.Invoke();
        }

        //  3. Rebirth Interruption
        public void NotifyRebirthInterrupted(CharacterDeathCauseEntry deathCause)
        {
            this.ResetRebirthRuntime(resetCount: false);

            this.OnRebirthInterrupted?.Invoke(deathCause);
        }

        //  4. IStatusEffectFlagConsumer implementation
        public void SetStatusEffectFlag(StatusEffectFlagTarget flagType, bool value)
        {
            if (flagType != StatusEffectFlagTarget.EnableRebirth) return;

            if (this.IsRebirthEnabled == value) return;

            this.IsRebirthEnabled = value;

            this.OnRebirthCapabilityChanged?.Invoke(value);
        }

        //  5. ICharacterRefreshable implementation
        public int RefreshmentConfigurePriority => 5;
        public void RefreshCharacter(CharacterRefreshContext context)
        {
            this.ResetRebirthRuntime(resetCount: true);

            // Do not independently change IsRebirthEnabled. The Status Effect Flag Handler owns that value.
        }

        // 6. ICharacterDeathDisableable implementation
        public int DeathDisablePriority => 20;
        public void DisableAfterCharacterDeath(CharacterDeathContext context)
        {
            this.ResetRebirthRuntime(resetCount: false);

            // StatusEffectController will clear the capability.
        }

        // --- Helpers ---
        //  1. Complete Rebirth
        private void CompleteRebirth()
        {
            if (!this.IsRebirthing) return;

            CharacterRebirthConfig config = this.RebirthConfig;

            uint attemptVersion = _attemptVersion;

            CharacterDeathCauseEntry initialDeathCause = _initialDeathCause;

            if (config == null || this.HPController == null)
            {
                this.HPController?.Kill(initialDeathCause);
                return;
            }

            int restoredHP = config.GetRestoredHP(this.HPController.MaxValue);

            // a. Restore secondary resources.
            if (config.RestoreStamina && this.StaminaController != null)
            {
                this.StaminaController.SetCurrentValue(this.StaminaController.MaxValue);
            }

            if (!this.IsActiveAttempt(attemptVersion)) return;

            if (config.RestoreFP && this.FPController != null)
            {
                this.FPController.SetCurrentValue(this.FPController.MaxValue);
            }

            if (!this.IsActiveAttempt(attemptVersion)) return;

            // b. Restore authoritative Life State and HP.
            bool completed = this.HPController.TryCompleteRebirth(restoredHP);
            if (!completed)
            {
                if (this.IsActiveAttempt(attemptVersion))
                {
                    Debug.LogError($"[{this.CharacterName}.{this.GetType().Name}] Failed to complete Rebirth.", this);

                    this.HPController.Kill(initialDeathCause);
                }

                return;
            }

            if (_attemptVersion != attemptVersion) return;

            if (!this.HPController.IsAlive) return;

            // c. Clear completed attempt information.
            this.ClearAttemptTiming();

            // d. Resume Character systems.
            CharacterIncapacitationUtility.ResumeCharacterSystems(this.CharacterRootController);

            if (_attemptVersion != attemptVersion) return;

            if (!this.HPController.IsAlive) return;

            // e. Notify completion.
            this.OnRebirthCompleted?.Invoke();
        }

        //  2. Attempt Validation
        private bool IsActiveAttempt(uint attemptVersion)
        {
            return _attemptVersion == attemptVersion && this.IsRebirthing;
        }

        //  3. Physical Cleanup
        private void StopPhysicalMovement()
        {
            if (this.Rigidbody2D == null) return;

            this.Rigidbody2D.linearVelocity = Vector2.zero;
            this.Rigidbody2D.angularVelocity = 0f;
        }

        //  4. Reset Runtime
        private void ClearAttemptTiming()
        {
            _rebirthStartTime = 0f;
            _rebirthEndTime = 0f;

            _initialDeathCause = default;
        }
        private void ResetRebirthRuntime(bool resetCount)
        {
            unchecked
            {
                _attemptVersion++;
            }

            this.ClearAttemptTiming();

            if (resetCount)
            {
                _rebirthCount = 0;
            }
        }
    }
}