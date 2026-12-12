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

        // 3. Rebirth (Optional)
        [Header("References (Character AI) - Rebirth (Optional)")]
        [SerializeField] private CharacterAIRebirthController _rebirthController;
        public CharacterAIRebirthController RebirthController => _rebirthController;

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

            this.RebirthController?.CacheConfigIfNull(this.CharacterAIProfile.RebirthConfig);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            // Cache AI-specific references before the base class invokes the virtual CacheCharacterConfigs() method.

            if (this.BrainController == null) _brainController = this.GetComponentInChildren<CharacterAIBrainController>(true);

            if (this.RebirthController == null) _rebirthController = this.GetComponentInChildren<CharacterAIRebirthController>(true);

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

            // Optional Rebirth
            if (this.CharacterAIProfile == null) return;

            if (this.CharacterAIProfile.RebirthConfig != null && this.RebirthController == null)
            {
                Debug.LogWarning($"[{this.gameObject.name}.{this.GetType().Name}] Rebirth Config is assigned, but no {nameof(CharacterAIRebirthController)} was found.", this);
            }
        }
    }
}