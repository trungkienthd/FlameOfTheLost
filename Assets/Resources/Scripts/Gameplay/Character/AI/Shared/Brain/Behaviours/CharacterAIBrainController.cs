using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class CharacterAIBrainController : CharacterBehaviourControllerBase,
        ICharacterRefreshable,
        ICharacterDeathDisableable,
        ICharacterIncapacitationHandler
    {
        // --- References ---
        protected CharacterAIRootController CharacterAIRootController => this.CharacterRootController as CharacterAIRootController;

        protected CharacterAIInputHandler AIInputHandler => this.CharacterAIRootController != null
            ? this.CharacterAIRootController.AIInputHandler
            : null;

        protected CharacterVisualController VisualController => this.CharacterRootController != null
            ? this.CharacterRootController.VisualController
            : null;

        protected CharacterAITargetDetectionHandler TargetDetectionHandler => this.CharacterRootController != null
            ? this.CharacterRootController.TargetDetectionHandler
            : null;

        // --- Runtime ---
        // 1. Death Disable State
        [Header("Runtime - Death Disable")]
        [SerializeField] private bool _isDeathDisabled;
        public bool IsDeathDisabled
        {
            get => _isDeathDisabled;
            private set => _isDeathDisabled = value;
        }

        // 2. Brain Activity Restrictions
        public bool IsBrainIncapacitated => this.CharacterRootController != null && this.CharacterRootController.IsIncapacitated;
        public bool IsBrainActivityBlocked => this.IsDeathDisabled || this.IsBrainIncapacitated;

        // 3. Current Target Information
        protected CharacterRootController CurrentTarget => !this.IsBrainActivityBlocked && this.TargetDetectionHandler != null
            ? this.TargetDetectionHandler.CurrentTarget
            : null;

        protected CharacterRootController CurrentAlertTarget => !this.IsBrainActivityBlocked && this.TargetDetectionHandler != null
            ? this.TargetDetectionHandler.CurrentAlertTarget
            : null;

        protected CharacterRootController CurrentAttackRangeTarget => !this.IsBrainActivityBlocked && this.TargetDetectionHandler != null
            ? this.TargetDetectionHandler.CurrentAttackRangeTarget
            : null;

        protected CharacterRootController CurrentFleeRangeTarget => !this.IsBrainActivityBlocked && this.TargetDetectionHandler != null
            ? this.TargetDetectionHandler.CurrentFleeRangeTarget
            : null;

        // --- Unity Callbacks ---
        protected virtual void Update()
        {
            if (this.IsBrainActivityBlocked) return;

            this.TickBrain();
        }

        // --- Public APIs ---
        // 1. ICharacterRefreshable implementation
        public virtual int RefreshmentConfigurePriority => 90;
        public virtual void RefreshCharacter(CharacterRefreshContext context)
        {
            this.IsDeathDisabled = false;

            this.ClearBrainTargets();
            this.ClearBrainMovementInput();

            this.OnBrainRefreshed(context);
        }

        // 2. ICharacterDeathDisableable implementation
        public virtual int DeathDisablePriority => 25;
        public virtual void DisableAfterCharacterDeath(CharacterDeathContext context)
        {
            this.IsDeathDisabled = true;

            this.ClearBrainTargets();
            this.ClearBrainMovementInput();

            this.OnBrainDeathDisabled(context);
        }

        // 3. ICharacterIncapacitationHandler implementation
        public virtual int IncapacitationPriority => 10;
        public virtual void SuspendForIncapacitation(CharacterIncapacitationContext context)
        {
            if (context.Character != this.CharacterRootController) return;

            if (this.IsDeathDisabled) return;
            if (!this.IsBrainIncapacitated) return;

            this.ClearBrainMovementInput();

            this.OnBrainIncapacitated(context);
        }
        public virtual void ResumeAfterIncapacitation(CharacterIncapacitationContext context)
        {
            if (context.Character != this.CharacterRootController) return;

            if (this.IsBrainActivityBlocked) return;

            this.ClearBrainMovementInput();

            this.OnBrainRecoveredFromIncapacitation(context);
        }

        // --- Helpers ---
        //  1. Brain decision loop
        protected virtual void TickBrain()
        {
        }

        //  2. Shared cleanup contracts
        protected virtual void ClearBrainTargets()
        {
            this.TargetDetectionHandler?.ClearAllTargets();
        }
        protected virtual void ClearBrainMovementInput()
        {
            this.AIInputHandler?.ClearMoveInput();
        }

        //  3. Character lifecycle hooks
        protected virtual void OnBrainRefreshed(CharacterRefreshContext context)
        {
        }
        protected virtual void OnBrainDeathDisabled(CharacterDeathContext context)
        {
        }

        //  4. Temporary incapacitation hooks
        protected virtual void OnBrainIncapacitated(CharacterIncapacitationContext context)
        {
        }
        protected virtual void OnBrainRecoveredFromIncapacitation(CharacterIncapacitationContext context)
        {
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            this.IsDeathDisabled = false;
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.CharacterAIRootController == null)
            {
                Debug.LogError($"[{this.CharacterName}.{this.GetType().Name}] Brain requires a {nameof(CharacterAIRootController)}.", this);
            }
        }
    }
}