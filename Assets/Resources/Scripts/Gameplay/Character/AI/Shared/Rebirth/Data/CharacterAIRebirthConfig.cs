using UnityEngine;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "Rbt_Chr_AI_New", menuName = "Data/FlameOfTheLost/Character/AI/RebirthConfig")]
    public class CharacterAIRebirthConfig : CharacterData
    {
        // --- Data / Configs ---
        // 1. Rebirth
        [Header("Rebirth")]
        [SerializeField, Min(0.05f)] private float _rebirthDuration = 3f;
        [SerializeField, Range(0.01f, 1f)] private float _restoredHPRatio = 1f;    
        [SerializeField, Min(-1)] [Tooltip("-1 = Unlimited; 0 = Disabled.")] private int _maxRebirthCount = -1;
        public float RebirthDuration => Mathf.Max(0.05f, _rebirthDuration);
        public float RestoredHPRatio => Mathf.Clamp(_restoredHPRatio, 0.01f, 1f);
        public int MaxRebirthCount => Mathf.Max(-1, _maxRebirthCount);
        public bool HasUnlimitedRebirths => this.MaxRebirthCount < 0;

        // 2. Resource Restoration
        [Header("Resource Restoration")]
        [SerializeField] private bool _restoreStamina = true;
        [SerializeField] private bool _restoreFP = false;
        public bool RestoreStamina => _restoreStamina;
        public bool RestoreFP => _restoreFP;

        // --- Public APIs ---
        public bool CanRebirth(int startedRebirthCount)
        {
            return this.HasUnlimitedRebirths || startedRebirthCount < this.MaxRebirthCount;
        }

        public int GetRestoredHP(int maxHP)
        {
            maxHP = Mathf.Max(1, maxHP);

            return Mathf.Clamp(Mathf.CeilToInt(maxHP * this.RestoredHPRatio), 1, maxHP);
        }
    }
}