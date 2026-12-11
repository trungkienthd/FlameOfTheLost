using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class CharacterAIRootController : CharacterRootController
    {
        // --- Data / Configs ---
        public abstract CharacterAIProfile CharacterAIProfile
        {
            get;
        }

        // --- References ---
        [Header("References - Rebirth (Optional)")]
        [SerializeField] private CharacterAIRebirthController _rebirthController;
        public CharacterAIRebirthController RebirthController => _rebirthController;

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
            // Must be cached before the base class invokes the virtual CacheCharacterConfigs() method.
            if (this.RebirthController == null) _rebirthController = this.GetComponentInChildren<CharacterAIRebirthController>(true);

            base.CacheInternalReferences();
        }

        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.CharacterAIProfile == null) return;

            if (this.CharacterAIProfile.RebirthConfig != null && this.RebirthController == null)
            {
                Debug.LogWarning($"[{this.gameObject.name}.{this.GetType().Name}] Rebirth Config is assigned, but no {nameof(CharacterAIRebirthController)} was found.", this);
            }
        }
    }
}