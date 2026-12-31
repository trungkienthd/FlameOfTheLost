using UnityEngine;

namespace FlameOfTheLost
{
    public class EnemyRootController : CharacterAIRootController<EnemyProfile>, ICharacterRewardDropProviderSource
    {
        // --- Data / Configs ---
        public EnemyProfile EnemyProfile => this.TypedProfile;

        // --- References ---
        [Header("References (Enemy) - Reward Drop")]
        [SerializeField] private CharacterRewardDropProvider _rewardDropProvider;
        public CharacterRewardDropProvider RewardDropProvider => _rewardDropProvider;

        public EnemyInputHandler EnemyInputHandler => this.AIInputHandler as EnemyInputHandler;
        public EnemyBrainController EnemyBrainController => this.BrainController as EnemyBrainController;

        // --- Helpers ---
        private void CacheEnemyConfigs()
        {
            if (this.EnemyProfile == null) return;

            this.RewardDropProvider?.CacheConfigIfNull(this.EnemyProfile.DefaultRewardDropProfile);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.RewardDropProvider == null) _rewardDropProvider = this.GetComponentInChildren<CharacterRewardDropProvider>(true);

            this.CacheEnemyConfigs();
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.EnemyInputHandler == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] {nameof(InputHandler)} must be an {nameof(EnemyInputHandler)}.", this);
            }

            if (this.RewardDropProvider == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] No {nameof(CharacterRewardDropProvider)} assigned.", this);
            }
        }
    }
}