using System;
using UnityEngine;

namespace FlameOfTheLost
{
    public class DamageReceivingHandler : CharacterCombatReceivingHandlerBase
    {
        // --- Runtime ---
        [Header("Runtime - Status Effects Flags")]
        [SerializeField] private bool _ignoreDamageReceived;
        public bool IgnoreDamageReceived => _ignoreDamageReceived;

        // --- Receiving Rules ---
        protected override StatusEffectFlagTarget IgnoreReceivingFlagTarget => StatusEffectFlagTarget.IgnoreDamageReceived;

        protected override bool IgnoreReceiving
        {
            get => _ignoreDamageReceived;
            set => _ignoreDamageReceived = value;
        }

        // Damage may still affect a character during Rebirth.
        protected override bool CanReceiveDuringRebirth => true;

        // --- Events ---
        public event Action<DamageAppliedContext> OnDamageApplied;

        // --- Internal APIs ---
        internal void ApplyDamage(
            IDamageable target,
            CharacterRootController source,
            GameObject sourceObject,
            int damageAmount)
        {
            if (!this.CanReceive()) return;
            if (target == null) return;

            CharacterRootController victim
                = this.CharacterRootController;

            CharacterDeathCauseEntry deathCause
                = CharacterDeathCauseGenerationUtility.FromDamageSource
                (
                    victim: victim,
                    sourceCharacter: source,
                    sourceObject: sourceObject,
                    reason: "Direct damage"
                );

            target.TakeDamage(damageAmount, deathCause);

            this.OnDamageApplied?.Invoke
            (
                new DamageAppliedContext
                (
                    source,
                    victim,
                    damageAmount
                )
            );
        }
    }
}