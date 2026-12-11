using System;
using UnityEngine;

namespace FlameOfTheLost
{
    [DisallowMultipleComponent]
    public sealed class CharacterAIRebirthController : CharacterConfiguredBehaviourBase<CharacterAIRebirthConfig>,
        ICharacterRefreshable,
        ICharacterDeathDisableable
    {
        // --- References ---
        private CharacterAIRootController CharacterAIRootController => this.CharacterRootController as CharacterAIRootController;

        private HPController HPController => this.CharacterRootController != null
            ? this.CharacterRootController.HPController
            : null;

        // --- Runtime ---
        [Header("Runtime - Rebirth States")]
        [SerializeField] private int _rebirthCount;
        [SerializeField] private float _rebirthStartTime;
        [SerializeField] private float _rebirthEndTime;
        [SerializeField] private CharacterDeathCauseEntry _initialDeathCause;
        public int RebirthCount => _rebirthCount;
        public float RebirthStartTime => _rebirthStartTime;
        public float RebirthEndTime => _rebirthEndTime;
        public CharacterDeathCauseEntry InitialDeathCause => _initialDeathCause;

        public bool IsRebirthing => this.HPController != null && this.HPController.IsRebirthing;

        public float RemainingRebirthDuration => this.IsRebirthing
            ? Mathf.Max(0f, _rebirthEndTime - Time.time)
            : 0f;

        public float RebirthProgress
        {
            get
            {
                if (!this.IsRebirthing) return 0f;

                float duration = _rebirthEndTime - _rebirthStartTime;
                if (duration <= 0f) return 1f;

                return Mathf.Clamp01((Time.time - _rebirthStartTime) / duration);
            }
        }

        // --- Events ---
        public event Action OnRebirthStarted;
        public event Action OnRebirthCompleted;
        public event Action<CharacterDeathCauseEntry> OnRebirthInterrupted;

        // --- Unity Callbacks ---
        private void Update()
        {
            if (!this.IsRebirthing) return;
            if (Time.time < _rebirthEndTime) return;

            this.CompleteRebirth();
        }

        // --- Public APIs ---
        // 1. Rebirth Eligibility
        public bool CanBeginRebirth()
        {
            if (!this.isActiveAndEnabled) return false;
            if (this.CharacterAIRootController == null) return false;
            if (this.Config == null) return false;
            if (this.HPController == null) return false;

            if (!this.HPController.IsAlive) return false;
            if (this.HPController.IsDeathDisabled) return false;

            return this.Config.CanRebirth(this.RebirthCount);
        }

        // 2. Begin Rebirth: Called exclusively by HPController after entering Rebirthing.
        internal void BeginRebirth(CharacterDeathCauseEntry initialDeathCause)
        {
            if (!this.IsRebirthing) return;

            _rebirthCount++;

            _initialDeathCause = initialDeathCause;

            _rebirthStartTime = Time.time;
            _rebirthEndTime = Time.time + this.Config.RebirthDuration;

            // Cancel outgoing combat activities.
            this.CharacterRootController.CombatController?.OnAttackWindowInterrupt();

            // Immediately remove existing movement velocity.
            Rigidbody2D body = this.CharacterRootController.Rigidbody2D;
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
            }

            this.OnRebirthStarted?.Invoke();
        }

        // 3. Interrupt Rebirth
        internal void NotifyRebirthInterrupted(CharacterDeathCauseEntry deathCause)
        {
            this.ResetRebirthRuntime(resetCount: false);

            this.OnRebirthInterrupted?.Invoke(deathCause);
        }

        // 4. ICharacterRefreshable implementation: Reset before the Resources Controller restores HP.
        public int RefreshmentConfigurePriority => 5;
        public void RefreshCharacter(CharacterRefreshContext context)
        {
            this.ResetRebirthRuntime(resetCount: true);
        }

        // 5. ICharacterDeathDisableable implementation
        public int DeathDisablePriority => 20;
        public void DisableAfterCharacterDeath(CharacterDeathContext context)
        {
            this.ResetRebirthRuntime(resetCount: false);
        }

        // --- Helpers ---
        private void CompleteRebirth()
        {
            if (!this.IsRebirthing) return;

            if (this.Config == null)
            {
                this.HPController.Kill(this.InitialDeathCause);
                return;
            }

            int restoredHP = this.Config.GetRestoredHP(this.HPController.MaxValue);

            // Restore secondary resources before resuming AI activities.
            if (this.Config.RestoreStamina)
            {
                StaminaController stamina = this.CharacterRootController.StaminaController;
                if (stamina != null)
                {
                    stamina.SetCurrentValue(stamina.MaxValue);
                }
            }

            if (this.Config.RestoreFP)
            {
                FPController fp = this.CharacterRootController.FPController;
                if (fp != null)
                {
                    fp.SetCurrentValue(fp.MaxValue);
                }
            }

            if (!this.HPController.TryCompleteRebirth(restoredHP)) return;

            this.ResetRebirthRuntime(resetCount: false);

            this.OnRebirthCompleted?.Invoke();
        }

        private void ResetRebirthRuntime(bool resetCount)
        {
            if (resetCount)
            {
                _rebirthCount = 0;
            }

            _rebirthStartTime = 0f;
            _rebirthEndTime = 0f;
            _initialDeathCause = null;
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            this.ResetRebirthRuntime(resetCount: true);
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.CharacterAIRootController == null)
            {
                Debug.LogError($"[{this.CharacterName}.{nameof(CharacterAIRebirthController)}] Rebirth requires a CharacterAIRootController.", this);
            }
        }
    }
}