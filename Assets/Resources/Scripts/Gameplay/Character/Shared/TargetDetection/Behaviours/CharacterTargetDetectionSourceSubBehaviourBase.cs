using System.Collections.Generic;

namespace FlameOfTheLost
{
    public abstract class CharacterTargetDetectionSourceSubBehaviourBase : CharacterTargetDetectionSubBehaviourBase
    {
        // --- Configs ---
        public abstract CharacterTargetDetectionRangeType RangeType
        {
            get;
        }

        // --- Runtime ---
        public virtual bool IsDetectionActive => this.IsBound && this.isActiveAndEnabled;

        // --- Public APIs ---
        public abstract void CollectDetectedCharacters(HashSet<CharacterRootController> characters);

        public virtual void RefreshDetection()
        {
            this.ClearDetectedCharacters();

            this.RequestPhysicalResynchronization();
        }

        // --- Helpers ---
        //  1. Character Registration
        protected void RegisterCharacter(CharacterRootController character)
        {
            if (!this.IsDetectionActive) return;

            this.TargetDetectionHandler.RegisterCharacter(this, character);
        }

        protected void UnregisterCharacter(CharacterRootController character)
        {
            if (!this.IsBound) return;

            this.TargetDetectionHandler.UnregisterCharacter(this, character);
        }

        protected void ClearDetectedCharacters()
        {
            if (!this.IsBound) return;

            this.TargetDetectionHandler.ClearDetectedCharacters(this);
        }

        //  2. Synchronization
        protected void RequestPhysicalResynchronization()
        {
            if (!this.IsBound) return;

            this.TargetDetectionHandler.RequestPhysicalResynchronization();
        }

        // --- FOTLSubBehaviour Overrides ---
        protected override void OnBound(CharacterTargetDetectionHandler brainBehaviour)
        {
            base.OnBound(brainBehaviour);

            brainBehaviour.RequestPhysicalResynchronization();
        }
        protected override void OnUnbinding(CharacterTargetDetectionHandler brainBehaviour)
        {
            brainBehaviour.ClearDetectedCharacters(this);

            base.OnUnbinding(brainBehaviour);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CleanupStates()
        {
            this.ClearDetectedCharacters();

            base.CleanupStates();
        }
    }
}