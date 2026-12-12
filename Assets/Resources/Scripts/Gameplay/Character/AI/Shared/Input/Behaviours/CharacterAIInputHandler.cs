using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class CharacterAIInputHandler : CharacterInputHandler
    {
        // --- References ---
        protected CharacterAIRootController CharacterAIRootController => this.CharacterRootController as CharacterAIRootController;

        protected CharacterAIBrainController BrainController => this.CharacterAIRootController != null
            ? this.CharacterAIRootController.BrainController
            : null;

        // --- FOTLMonoBehaviour Overrides ---
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.CharacterAIRootController == null)
            {
                Debug.LogError($"[{this.CharacterName}.{this.GetType().Name}] AI Input requires a {nameof(CharacterAIRootController)}.", this);
            }
        }
    }
}