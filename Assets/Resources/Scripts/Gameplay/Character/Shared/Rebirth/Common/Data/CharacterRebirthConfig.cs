using UnityEngine;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "Rbt_Chr_New", menuName = "Data/FlameOfTheLost/Character/Shared/Rebirth/RebirthConfig")]
    public class CharacterRebirthConfig : CharacterData
    {
        // --- Configurations ---
        // 1. Timing
        [Header("Timing")]
        [SerializeField, Min(0.05f)] private float _rebirthDuration = 3f;
        public float RebirthDuration => Mathf.Max(0.05f, _rebirthDuration);

        // 2. Resource Restoration
        [Header("Resource Restoration")]
        [SerializeField, Range(0.01f, 1f)] private float _restoredHPRatio = 1f;
        [SerializeField] private bool _restoreStamina = true;
        [SerializeField] private bool _restoreFP = false;
        public float RestoredHPRatio => Mathf.Clamp(_restoredHPRatio, 0.01f, 1f);
        public bool RestoreStamina => _restoreStamina;
        public bool RestoreFP => _restoreFP;

        // 3. Attempt Limitation
        [Header("Attempt Limitation")]
        [SerializeField, Min(-1)] [Tooltip("-1 = Unlimited attempts.")] private int _maxRebirthCount = -1;
        public int MaxRebirthCount => Mathf.Max(-1, _maxRebirthCount);

        // --- Public APIs ---
        public bool CanRebirth(int startedRebirthCount)
        {
            if (this.MaxRebirthCount < 0) return true;

            return startedRebirthCount < this.MaxRebirthCount;
        }

        public int GetRestoredHP(int maxHP)
        {
            if (maxHP <= 0) return 0;

            return Mathf.Clamp(Mathf.CeilToInt(maxHP * this.RestoredHPRatio), 1, maxHP);
        }
    }
}