using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class CharacterVisualLocomotionAnimationHandlerSubBehaviourBase : FOTLSubBehaviour<CharacterVisualLocomotionAnimationHandler>
    {
        // --- References ---
        protected CharacterRootController CharacterRootController => this.BrainBehaviour != null
            ? this.BrainBehaviour.GetCharacter()
            : null;

        protected string CharacterName => this.CharacterRootController != null
            ? this.CharacterRootController.gameObject.name
            : this.gameObject.name;
    }
}
