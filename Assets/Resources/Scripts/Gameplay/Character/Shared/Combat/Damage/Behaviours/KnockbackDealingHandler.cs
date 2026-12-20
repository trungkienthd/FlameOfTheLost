using UnityEngine;

namespace FlameOfTheLost
{
    public class KnockbackDealingHandler : HitboxDealingHandlerBase
    {
        [Header("Runtime - Knockback Payload")]
        [SerializeField] private float _baseKnockbackForce;
        [SerializeField] private float _knockbackDealtMultiplier = 1f;
        [SerializeField] private float _knockbackDealtAddFlat;

        [SerializeField] private float _knockbackForce;
        public float EffectiveKnockbackForce => _knockbackForce;

        internal void ConfigureKnockback(float force, float multiplier = 1f, float additive = 0f)
        {
            _baseKnockbackForce = Mathf.Max(0f, force);
            _knockbackDealtMultiplier = Mathf.Max(0f, multiplier);
            _knockbackDealtAddFlat = additive;
            _knockbackForce = Mathf.Max(0f, _baseKnockbackForce * _knockbackDealtMultiplier + _knockbackDealtAddFlat);
        }
    }
}

