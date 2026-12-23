using UnityEngine;
using UnityEngine.Serialization;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "Rbt_Chr_New", menuName = "Data/FlameOfTheLost/Character/Shared/Rebirth/RebirthConfig")]
    public class CharacterRebirthConfig : CharacterData
    {
        // --- Data / Configs ---
        //  1. Timing
        [Header("Timing")]
        [FormerlySerializedAs("_rebirthDuration")]
        [SerializeField, Min(0.05f)] private float _preRebirthDuration = 3f;
        [SerializeField, Min(0.05f)] private float _protectedRebirthDuration = 1f;
        public float PreRebirthDuration => Mathf.Max(0.05f, _preRebirthDuration);
        public float RebirthDuration => Mathf.Max(0.05f, _protectedRebirthDuration);

        // 2. Attempt Limitation
        [Header("Attempt Limitation")]
        [SerializeField, Min(-1)]
        [Tooltip("-1 = Unlimited rebirth attempts.")]
        private int _maxRebirthCount = -1;
        public int MaxRebirthCount => Mathf.Max(-1, _maxRebirthCount);

        // --- Public APIs ---
        public bool CanRebirth(int startedRebirthCount)
        {
            if (this.MaxRebirthCount < 0) return true;

            return startedRebirthCount < this.MaxRebirthCount;
        }
    }
}