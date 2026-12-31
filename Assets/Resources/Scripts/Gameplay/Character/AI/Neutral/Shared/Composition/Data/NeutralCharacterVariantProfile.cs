using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class NeutralCharacterVariantProfile : CharacterAIVariantProfile, ICharacterRewardDropVariantProfileSource
    {
        // 1. Character
        public abstract NeutralCharacterProfile NeutralCharacterProfile { get; }

        public sealed override CharacterAIProfile CharacterProfile => this.NeutralCharacterProfile;

        // 2. Reward
        [Header("Reward")]
        [SerializeField] private CharacterRewardDropProfile _rewardDropProfile;
        public CharacterRewardDropProfile RewardDropProfile => _rewardDropProfile;

        public CharacterRewardDropProfile ResolvedRewardDropProfile => this.RewardDropProfile != null
            ? this.RewardDropProfile
            : this.NeutralCharacterProfile?.DefaultRewardDropProfile;
    }
}