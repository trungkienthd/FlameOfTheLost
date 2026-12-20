using System;
using UnityEngine;

namespace FlameOfTheLost
{
    [RequireComponent(typeof(CharacterCombatHitReceivingHandler), typeof(KnockbackReceivingHandler))]
    public class DamageReceivingHandler : CharacterCombatSubBehaviourBase, IStatusEffectFlagConsumer
    {
        // --- Runtime ---
        [Header("Runtime - Status Effects Flags")]
        [SerializeField] private bool _ignoreDamageReceived;
        public bool IgnoreDamageReceived => _ignoreDamageReceived;

        // Retain the previous serialized provider assignment for existing prefabs.
        [HideInInspector, SerializeField] private MonoBehaviour _hitInvulnerabilityProviderSource;
        internal MonoBehaviour LegacyHitInvulnerabilityProviderSource => _hitInvulnerabilityProviderSource;

        // --- Evenets ---
        public event Action<DamageAppliedContext> OnDamageApplied;

        // --- Public APIs ---
        public void SetStatusEffectFlag(StatusEffectFlagTarget flagType, bool value)
        {
            if (flagType == StatusEffectFlagTarget.IgnoreDamageReceived) _ignoreDamageReceived = value;
        }

        // --- Internal APIs ---
        internal void ApplyDamage(IDamageable target, CharacterRootController source, GameObject sourceObject, int damageAmount)
        {
            if (!this.EnsureBound() || this.IgnoreDamageReceived || target == null) return;

            var victim = this.CharacterRootController;

            CharacterDeathCauseEntry deathCause = CharacterDeathCauseGenerationUtility.FromDamageSource
            (
                victim: victim, 
                sourceCharacter: source, 
                sourceObject: sourceObject, 
                reason: "Direct damage"
            );

            target.TakeDamage(damageAmount, deathCause);
            this.OnDamageApplied?.Invoke(new DamageAppliedContext(source, victim, damageAmount));
        }
    }
}
