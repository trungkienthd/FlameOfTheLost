using UnityEngine;

namespace FlameOfTheLost
{
    public class KnockbackReceivingHandler : FOTLMonoBehaviour, 
        IStatusEffectStatModifierMultiplierConsumer, 
        IStatusEffectStatModifierAdditiveConsumer
    {
        // --- References ---
        [Header("References")]
        [SerializeField] private Rigidbody2D _rigidbody2D;
        public Rigidbody2D Rigidbody2D
        {
            get => _rigidbody2D;
            private set => _rigidbody2D = value;
        }

        [SerializeField] private CharacterRootController _characterRootController;
        private CharacterRootController CharacterRootController => _characterRootController;

        // --- Data / Configs ---
        [Header("Configs")]
        [SerializeField] private float _massScale = 1f;
        public float MassScale
        {
            get => _massScale;
            private set => _massScale = value;
        }

        // --- Runtime ---
        //  1. Status Effects Modifiers
        [Header("Runtime - Status Effects Modifiers")]
        [SerializeField] private float _knockbackTakenMultiplier = 1f;
        [SerializeField] private float _knockbackTakenAdditiveFlat = 0f;
        public float KnockbackTakenMultiplier
        {
            get => _knockbackTakenMultiplier;
            private set => _knockbackTakenMultiplier = Mathf.Max(0f, value);
        }
        public float KnockbackTakenAdditiveFlat
        {
            get => _knockbackTakenAdditiveFlat;
            private set => _knockbackTakenAdditiveFlat = value;
        }

        // --- Public APIs ---
        //  1. Apply knockback
        public void ApplyKnockback(Vector2 direction, float force)
        {
            if (this.Rigidbody2D == null) return;

            // Prevent new knockback during temporary incapacitation.
            if (this.CharacterRootController != null && this.CharacterRootController.HPController != null && this.CharacterRootController.HPController.IsRebirthing) return;

            // Calculate effective force with status effect modifiers.
            float effectiveForce = Mathf.Max(0f, force * this.KnockbackTakenMultiplier + this.KnockbackTakenAdditiveFlat);

            // Avoid cancelling existing velocity for an ineffective impulse.
            if (effectiveForce <= 0f) return;
            if (direction.sqrMagnitude <= 0.000001f) return;

            this.Rigidbody2D.linearVelocity = Vector2.zero;

            Vector2 knockbackForce = direction.normalized * effectiveForce * this.MassScale;

            this.Rigidbody2D.AddForce(knockbackForce, ForceMode2D.Impulse);
        }

        //  2. Status Effect Stat Modifier application
        public void SetStatusEffectStatModifierMultiplier(StatusEffectStatModifierTarget target, float multiplier)
        {
            if (target == StatusEffectStatModifierTarget.KnockbackReceived)
            {
                this.KnockbackTakenMultiplier = multiplier;
            }
        }
        public void SetStatusEffectStatModifierAdditiveFlat(StatusEffectStatModifierTarget target, float additiveFlat)
        {
            if (target == StatusEffectStatModifierTarget.KnockbackReceived)
            {
                this.KnockbackTakenAdditiveFlat = additiveFlat;
            }
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.Rigidbody2D == null) this.Rigidbody2D = this.GetComponentInParent<Rigidbody2D>();

            if (this.CharacterRootController == null) _characterRootController = this.GetComponentInParent<CharacterRootController>();
        }
    }
}