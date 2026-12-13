using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class CharacterAIRootController : CharacterRootController
    {
        // --- References ---
        // 1. Input
        public CharacterAIInputHandler AIInputHandler => this.InputHandler as CharacterAIInputHandler;

        // 2. Brain
        [Header("References (Character AI) - Brain")]
        [SerializeField] private CharacterAIBrainController _brainController;
        public CharacterAIBrainController BrainController => _brainController;

        // --- Data / Configs ---
        public abstract CharacterAIProfile CharacterAIProfile
        {
            get;
        }

        // --- Helpers ---
        protected override void CacheCharacterConfigs()
        {
            base.CacheCharacterConfigs();

            if (this.CharacterAIProfile == null) return;
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            if (this.BrainController == null) _brainController = this.GetComponentInChildren<CharacterAIBrainController>(true);

            base.CacheInternalReferences();
        }

        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            // AI Brain
            if (this.BrainController == null)
            {
                Debug.LogWarning($"[{this.gameObject.name}.{this.GetType().Name}] No {nameof(CharacterAIBrainController)} assigned.", this);
            }

            // AI Input
            if (this.AIInputHandler == null)
            {
                Debug.LogWarning($"[{this.gameObject.name}.{this.GetType().Name}] No compatible {nameof(CharacterAIInputHandler)} assigned.", this);
            }
        }
    }
}