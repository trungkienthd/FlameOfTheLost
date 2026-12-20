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

        // --- Runtime ---
        // 1. Variant Target Detection
        private CharacterTargetDetectionConfig _variantTargetDetectionConfig;
        public CharacterTargetDetectionConfig VariantTargetDetectionConfig => _variantTargetDetectionConfig;
        public override CharacterTargetDetectionConfig ResolvedTargetDetectionConfig => this.VariantTargetDetectionConfig != null
            ? this.VariantTargetDetectionConfig
            : base.ResolvedTargetDetectionConfig;

        // --- Public APIs ---
        // 1. Variant Configuration
        public void ApplyVariantTargetDetectionConfig(CharacterTargetDetectionConfig variantConfig)
        {
            // Null explicitly clears any previous variant override.
            _variantTargetDetectionConfig = variantConfig;

            CharacterTargetDetectionHandler detectionHandler = this.TargetDetectionHandler;

            // Support configuration before CharacterRootController has completed its internal reference caching.
            if (detectionHandler == null)
            {
                detectionHandler = this.GetComponentInChildren<CharacterTargetDetectionHandler>(true);
            }

            if (detectionHandler == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] Missing {nameof(CharacterTargetDetectionHandler)}.", this);
                return;
            }

            detectionHandler.ApplyDetectionConfig(this.ResolvedTargetDetectionConfig);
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
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            this.BrainController?.Bind(this);
        }
        protected override void UnbindInternalReferences()
        {
            base.UnbindInternalReferences();

            this.BrainController?.Unbind(this);
        }
    }
}