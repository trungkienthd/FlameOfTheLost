using UnityEngine;

namespace FlameOfTheLost
{
    public class KnockbackReceivingHandler : CharacterCombatReceivingHandlerBase,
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

        // --- Data / Configs ---
        [Header("Configs")]
        [SerializeField] private float _massScale = 1f;
        public float MassScale
        {
            get => _massScale;
            private set => _massScale = value;
        }

        // --- Runtime ---
        //  1. Status Effect Flags
        [Header("Runtime - Status Effect Flags")]
        [SerializeField] private bool _ignoreKnockbackReceived;
        public bool IgnoreKnockbackReceived
        {
            get => _ignoreKnockbackReceived;
            private set => _ignoreKnockbackReceived = value;
        }

        //  2. Status Effect Modifiers
        [Header("Runtime - Status Effect Modifiers")]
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

        //  3. Receiving Rules (Overriden)
        protected override StatusEffectFlagTarget IgnoreReceivingFlagTarget => StatusEffectFlagTarget.IgnoreKnockbackReceived;

        protected override bool IgnoreReceiving
        {
            get => this.IgnoreKnockbackReceived;
            set => this.IgnoreKnockbackReceived = value;
        }

        protected override bool CanReceiveDuringPreRebirth => false;

        // --- Public APIs ---
        //  1. Apply Knockback
        public void ApplyKnockback(Vector2 direction, float force)
        {
            if (!this.CanReceive()) return;
            if (this.Rigidbody2D == null) return;

            // Calculate effective force with Status Effect modifiers.
            float effectiveForce = Mathf.Max(0f, force * this.KnockbackTakenMultiplier + this.KnockbackTakenAdditiveFlat);

            // Avoid cancelling existing velocity for an ineffective impulse.
            if (effectiveForce <= 0f) return;
            if (direction.sqrMagnitude <= 0.000001f) return;

            this.Rigidbody2D.linearVelocity = Vector2.zero;

            Vector2 knockbackForce = direction.normalized * effectiveForce * this.MassScale;

            this.Rigidbody2D.AddForce(knockbackForce, ForceMode2D.Impulse);
        }

        //  2. Status Effect Modifier consumption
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
        }

        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.Rigidbody2D == null)
            {
                Debug.LogError($"[{this.CharacterName}.{nameof(KnockbackReceivingHandler)}] Missing {nameof(UnityEngine.Rigidbody2D)} reference.", this);
            }
        }
    }
}