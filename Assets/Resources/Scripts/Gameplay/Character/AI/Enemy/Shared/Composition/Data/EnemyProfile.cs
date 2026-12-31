using UnityEngine;
using UnityEngine.Serialization;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "Chr_Enemy_New", menuName = "Data/FlameOfTheLost/Character/AI/Enemy/EnemyProfile")]
    public class EnemyProfile : CharacterAIProfile, ICharacterRewardDropProfileSource
    {
        // 1. Reward
        [Header("Reward")]
        [FormerlySerializedAs("_rewardDropProfile")]
        [SerializeField] private CharacterRewardDropProfile _defaultRewardDropProfile;
        public CharacterRewardDropProfile DefaultRewardDropProfile => _defaultRewardDropProfile;
    }
}