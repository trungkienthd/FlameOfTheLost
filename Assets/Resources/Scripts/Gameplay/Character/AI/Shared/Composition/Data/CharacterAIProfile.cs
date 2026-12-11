using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class CharacterAIProfile : CharacterProfile
    {
        // --- Data / Configs ---
        // 1. Rebirth
        [Header("Rebirth (Optional)")]
        [SerializeField] private CharacterAIRebirthConfig _rebirthConfig;
        public CharacterAIRebirthConfig RebirthConfig => _rebirthConfig;
    }
}