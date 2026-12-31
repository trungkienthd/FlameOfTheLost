using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class NeutralCharacterRootController : CharacterAIRootController, ICharacterRewardDropProviderSource
    {
        // --- Data / Configs ---
        public abstract NeutralCharacterProfile NeutralCharacterProfile { get; }

        // --- References ---
        [Header("References (Neutral Character-only)")]
        [SerializeField] private CharacterRewardDropProvider _rewardDropProvider;
        public CharacterRewardDropProvider RewardDropProvider => _rewardDropProvider;

        public NeutralCharacterInputHandler NeutralCharacterInputHandler => this.AIInputHandler as NeutralCharacterInputHandler;
        public NeutralCharacterBrainController NeutralCharacterBrainController => this.BrainController as NeutralCharacterBrainController;

        // --- Helpers ---
        protected virtual void CacheNeutralCharacterConfigs()
        {
            if (this.NeutralCharacterProfile == null) return;

            this.RewardDropProvider?.CacheConfigIfNull(this.NeutralCharacterProfile.DefaultRewardDropProfile);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.RewardDropProvider == null) _rewardDropProvider = this.GetComponentInChildren<CharacterRewardDropProvider>(true);

            this.CacheNeutralCharacterConfigs();
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.NeutralCharacterInputHandler == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] {nameof(this.InputHandler)} must be a {nameof(NeutralCharacterInputHandler)}.", this);
            }
        }
    }
}