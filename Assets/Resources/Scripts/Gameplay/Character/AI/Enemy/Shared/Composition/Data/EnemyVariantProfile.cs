using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class EnemyVariantProfile : CharacterAIVariantProfile, ICharacterRewardDropVariantProfileSource
    {
        // 1. Character
        [Header("Character")]
        [SerializeField] private EnemyProfile _characterProfile;
        public EnemyProfile EnemyCharacterProfile => _characterProfile;
        public override CharacterAIProfile CharacterProfile => this.EnemyCharacterProfile;

        // 2. Reward
        [Header("Reward")]
        [SerializeField] private CharacterRewardDropProfile _rewardDropProfile;
        public CharacterRewardDropProfile RewardDropProfile => _rewardDropProfile;
        public CharacterRewardDropProfile ResolvedRewardDropProfile => this.RewardDropProfile != null
            ? this.RewardDropProfile
            : this.EnemyCharacterProfile?.DefaultRewardDropProfile;
    }
}