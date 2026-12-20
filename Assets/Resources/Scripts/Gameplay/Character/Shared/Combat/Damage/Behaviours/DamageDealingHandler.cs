using UnityEngine;

namespace FlameOfTheLost
{
    public class DamageDealingHandler : HitboxDealingHandlerBase
    {
        // -- Data / Configs ---
        [Header("Configs - Hit Rules")]
        [SerializeField] private bool _respectFactionTargetMatrix = true;
        private bool RespectFactionTargetMatrix => _respectFactionTargetMatrix;

        // --- Runtime ---
        [Header("Runtime - Damage Payload")]
        [SerializeField] private int _baseDamageAmount;
        [SerializeField] private float _damageDealtMultiplier = 1f;
        [SerializeField] private float _damageDealtAddFlat;

        [SerializeField] private int _damageAmount;
        public int EffectiveDamageAmount => _damageAmount;

        // --- Internap APIs ---
        internal void ConfigureDamage(int amount, float multiplier = 1f, float additive = 0f)
        {
            _baseDamageAmount = Mathf.Max(0, amount);
            _damageDealtMultiplier = Mathf.Max(0f, multiplier);
            _damageDealtAddFlat = additive;
            _damageAmount = Mathf.Max(0, Mathf.RoundToInt(_baseDamageAmount * _damageDealtMultiplier + _damageDealtAddFlat));
        }
        internal bool CanHit(IDamageable target)
        {
            if (!this.IsBound || target == null) return false;

            return !this.RespectFactionTargetMatrix || CharacterTargetValidationUtility.CanTarget(this.HitboxController.SourceCharacterFaction, target.CharacterFaction);
        }
    }
}

