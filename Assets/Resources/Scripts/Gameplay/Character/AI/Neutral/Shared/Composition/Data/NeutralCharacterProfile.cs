using UnityEngine;
using UnityEngine.Serialization;

namespace FlameOfTheLost
{
    public abstract class NeutralCharacterProfile : CharacterAIProfile, ICharacterRewardDropProfileSource
    {
        // 1. Reward
        [Header("Reward")]
        [FormerlySerializedAs("_rewardDropProfile")]
        [SerializeField] private CharacterRewardDropProfile _defaultRewardDropProfile;
        public CharacterRewardDropProfile DefaultRewardDropProfile => _defaultRewardDropProfile;
    }
}