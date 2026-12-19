using System;
using UnityEngine;

namespace FlameOfTheLost
{
    [RequireComponent(typeof(KnockbackReceivingHandler))]
    public class DamageReceivingHandler : CharacterBehaviourControllerBase, IStatusEffectFlagConsumer
    {
        // --- References ---
        private HPController HPController => this.CharacterRootController.ResourcesController.HP;
        private CharacterCombatController CombatController => this.CharacterRootController.CombatController;

        [Header("References - Knockback")]
        [SerializeField] private KnockbackReceivingHandler _knockbackHandler;
        private KnockbackReceivingHandler KnockbackHandler => _knockbackHandler;

        [Header("References - Hit Invulnerability")]
        [SerializeField] private MonoBehaviour _hitInvulnerabilityProviderSource;

        private ICharacterHitInvulnerabilityProvider _hitInvulnerabilityProvider;
        private MonoBehaviour HitInvulnerabilityProviderSource => _hitInvulnerabilityProviderSource;
        private ICharacterHitInvulnerabilityProvider HitInvulnerabilityProvider => _hitInvulnerabilityProvider;

        // --- Runtime ---
        //  1. Status Effects Flags (Runtime)
        [Header("Status Effects Flags (Runtime)")]
        [SerializeField] private bool _ignoreDamageReceived;
        [SerializeField] private bool _ignoreKnockbackReceived;
        public bool IgnoreDamageReceived
        {
            get => _ignoreDamageReceived;
            private set => _ignoreDamageReceived = value;
        }
        public bool IgnoreKnockbackReceived
        {
            get => _ignoreKnockbackReceived;
            private set => _ignoreKnockbackReceived = value;
        }

        //  2. Last Hit Event's attributes
        private int _lastHitFrame = -1;
        private IDamager _lastDamager = null;
        private int LastHitFrame
        {
            get => _lastHitFrame;
            set => _lastHitFrame = value;
        }
        private IDamager LastDamager
        {
            get => _lastDamager;
            set => _lastDamager = value;
        }

        // --- Events ---
        public event Action<DamageAppliedContext> OnDamageApplied;

        // --- Unity Callbacks ---
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (this.HPController == null || this.HPController.IsDead || this.HPController.IsDeathDisabled) return;
            if (!(this.HPController is IDamageable targetDamageable)) return;
            if (!other.TryGetComponent<IDamager>(out var damagerObj)) return;

            CharacterRootController target = this.CharacterRootController;

            // a. Faction validation
            var damager = damagerObj;

            DamageDealingHandler damageDealingHandler = damager as DamageDealingHandler;
            if (damageDealingHandler != null && !damageDealingHandler.CanHit(targetDamageable)) return;

            // b. Hit invulnerability
            if (this.ShouldAvoidIncomingHit()) return;

            // c. Duplicate-frame protection
            if (Time.frameCount == this.LastHitFrame && System.Object.ReferenceEquals(this.LastDamager, damager)) return;

            // d. Once-per-target hitbox registration
            if (other.TryGetComponent<HitboxController>(out var hitboxController))
            {
                if (!hitboxController.TryRegisterHitTarget(target)) return;
            }

            this.LastHitFrame = Time.frameCount;
            this.LastDamager = damager;

            // Capture the state before the incoming hit.
            bool wasRebirthing = this.HPController.IsRebirthing;

            // e. Interrupt existing outgoing attacks.
            if (this.HPController.IsAlive)
            {
                this.CombatController?.OnAttackWindowInterrupt();
            }

            // f. Calculate knockback direction.
            Vector2 direction = damager.OriginTransform != null
                ? (this.transform.position - damager.OriginTransform.position).normalized
                : Vector2.zero;

            // g. Apply incoming damage.
            if (!this.IgnoreDamageReceived)
            {
                CharacterDeathCauseEntry deathCause = CharacterDeathCauseGenerationUtility.FromDamageSource
                (
                    victim: this.CharacterRootController,
                    sourceCharacter: damager.SourceCharacter,
                    sourceObject: other.gameObject,
                    reason: "Direct damage"
                );

                int damageAmount = damager.EffectiveDamageAmount;

                targetDamageable.TakeDamage(damageAmount, deathCause);

                var damageAppliedContext = new DamageAppliedContext
                (
                    attacker: damager.SourceCharacter,
                    victim: this.CharacterRootController,
                    damageAmount: damageAmount
                );
                this.OnDamageApplied?.Invoke(damageAppliedContext);
            }

            // h. Apply knockback.
            // Suppress knockback if this hit initiated or interrupted Rebirth.
            if (!this.IgnoreKnockbackReceived && !wasRebirthing && !this.HPController.IsRebirthing)
            {
                this.KnockbackHandler?.ApplyKnockback(direction, damager.EffectiveKnockbackForce);
            }

            // i. Notify hit confirmation.
            if (hitboxController != null)
            {
                hitboxController.NotifyHitConfirmed
                (
                    target: target,
                    characterTarget: target
                );
            }

            // j. Notify the damager.
            damageDealingHandler?.OnSuccessfulHit();
        }

        // --- Public APIs ---
        //  1. IStatusEffectFlagConsumer implementation
        public void SetStatusEffectFlag(StatusEffectFlagTarget flagType, bool value)
        {
            switch (flagType)
            {
                case StatusEffectFlagTarget.IgnoreDamageReceived:
                    this.IgnoreDamageReceived = value;
                    return;

                case StatusEffectFlagTarget.IgnoreKnockbackReceived:
                    this.IgnoreKnockbackReceived = value;
                    return;

                default:
                    return;
            }
        }

        // --- Helpers ---
        private bool ShouldAvoidIncomingHit()
        {
            // Rebirthing characters cannot evade incoming attacks.
            if (this.HPController != null && this.HPController.IsRebirthing) return false;

            return this.HitInvulnerabilityProvider != null && this.HitInvulnerabilityProvider.IsHitInvulnerable;
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (!this.KnockbackHandler) _knockbackHandler = this.GetComponent<KnockbackReceivingHandler>();

            if (this.HitInvulnerabilityProvider == null)
            {
                if (this.HitInvulnerabilityProviderSource == null)
                {
                    _hitInvulnerabilityProviderSource = this.CharacterRootController.DodgeController;
                }

                if (this.HitInvulnerabilityProviderSource != null)
                {
                    _hitInvulnerabilityProvider = this.HitInvulnerabilityProviderSource as ICharacterHitInvulnerabilityProvider;
                }

                if (this.HitInvulnerabilityProvider == null)
                {
                    _hitInvulnerabilityProvider = this.GetComponentInParent<ICharacterHitInvulnerabilityProvider>();
                }

                if (this.HitInvulnerabilityProvider == null)
                {
                    _hitInvulnerabilityProvider = this.GetComponentInChildren<ICharacterHitInvulnerabilityProvider>(true);
                }
            }
        }
    }
}
