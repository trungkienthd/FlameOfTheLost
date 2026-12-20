using System;

namespace FlameOfTheLost
{
    public abstract class CharacterLocomotionVisualModeProviderBase : CharacterVisualLocomotionAnimationHandlerSubBehaviourBase
    {
        // --- References ---

        protected bool IsGameplayInitialized 
        { 
            get; 
            private set; 
        }

        // --- Events ---
        public event Action OnLocomotionVisualModeChanged;

        // --- Public APIs ---
        public abstract CharacterLocomotionMode GetLocomotionMode();

        public virtual CharacterCarryItemType GetCarryItemType() => CharacterCarryItemType.None;

        public virtual LightSourceType GetLightSourceType() => LightSourceType.None;

        // --- Helpers ---
        internal bool IsBoundTo(CharacterVisualLocomotionAnimationHandler locomotionAnimationHandler)
        {
            return this.IsBound && this.BrainBehaviour == locomotionAnimationHandler;
        }

        protected void NotifyLocomotionVisualModeChanged()
        {
            this.OnLocomotionVisualModeChanged?.Invoke();
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void InitializeGameplay()
        {
            base.InitializeGameplay();

            this.IsGameplayInitialized = true;
        }
    }
}