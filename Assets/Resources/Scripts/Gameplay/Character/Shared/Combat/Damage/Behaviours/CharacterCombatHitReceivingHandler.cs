using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [RequireComponent(typeof(DamageReceivingHandler), typeof(KnockbackReceivingHandler))]
    public sealed class CharacterCombatHitReceivingHandler : CharacterCombatSubBehaviourBase
    {
        // --- References ---
        [Header("References - Hit Invulnerability")]
        [SerializeField] private MonoBehaviour _hitInvulnerabilityProviderSource;
        private ICharacterHitInvulnerabilityProvider _hitInvulnerabilityProvider;
        private int _lastHitFrame = -1;
        private readonly HashSet<IDamager> _frameDamagers = new();

        // --- Public APIs ---
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!this.IsBound || other == null) return;
            var root = this.CharacterRootController;
            var hp = root?.ResourcesController?.HP;
            if (hp == null || hp.IsDead || hp.IsDeathDisabled || this.CombatController.IsDeathDisabled) return;
            if (hp is not IDamageable target || !other.TryGetComponent<IDamager>(out var damager)) return;
            if (damager is IHitFilter filter && !filter.CanHit(target)) return;
            if (!hp.IsRebirthing && IsInvulnerable()) return;

            if (_lastHitFrame != Time.frameCount)
            {
                _lastHitFrame = Time.frameCount;
                _frameDamagers.Clear();
            }
            if (_frameDamagers.Contains(damager)) return;

            other.TryGetComponent<HitboxController>(out var hitbox);

            if (hitbox != null && !hitbox.TryRegisterHitTarget(root)) return;

            _frameDamagers.Add(damager);

            // Snapshot payload before callbacks can change either character's state.
            var attacker = damager.SourceCharacter;
            int damage = damager.EffectiveDamageAmount;
            float knockback = damager.EffectiveKnockbackForce;
            Vector2 direction = damager.OriginTransform != null 
                ? (root.transform.position - damager.OriginTransform.position).normalized 
                : Vector2.zero;

            if (hitbox is ProjectileHitboxController)
            {
                var projectileBody = other.attachedRigidbody;
                if (projectileBody != null && projectileBody.linearVelocity.sqrMagnitude > 0.000001f)
                {
                    direction = projectileBody.linearVelocity.normalized;
                }
            }
            bool wasRebirthing = hp.IsRebirthing;

            if (hp.IsAlive) this.CombatController.OnAttackWindowInterrupt();

            this.CombatController.DamageReceivingHandler?.ApplyDamage(target, attacker, other.gameObject, damage);

            if (!wasRebirthing && !hp.IsRebirthing && !hp.IsDead)
            {
                this.CombatController.KnockbackReceivingHandler?.ApplyKnockback(direction, knockback);
            }

            hitbox?.NotifyHitConfirmed(root, root);

            if (damager is IHitPostProcessor postProcessor)
            {
                postProcessor.OnSuccessfulHit();
            }
        }

        // --- Helpers ---
        private bool IsInvulnerable()
        {
            var source = _hitInvulnerabilityProviderSource;

            if (source is null)
            {
                Debug.LogError($"[{this.CharacterName}.{nameof(CharacterCombatHitReceivingHandler)}] {(nameof(ICharacterHitInvulnerabilityProvider))} is missing.", this);
            }

            if (source is ICharacterHitInvulnerabilityProvider provider) return provider.IsHitInvulnerable;

            if (_hitInvulnerabilityProvider == null)
            {
                _hitInvulnerabilityProvider = this.CharacterRootController?.DodgeController as ICharacterHitInvulnerabilityProvider;
            }

            return _hitInvulnerabilityProvider != null && _hitInvulnerabilityProvider.IsHitInvulnerable;
        }

        // --- Internal APIs ---
        internal void ClearHitTracking()
        {
            _lastHitFrame = -1;
            _frameDamagers.Clear();
        }

        // --- FOTLSubBehaviour Overrides ---
        protected override void OnUnbound(CharacterCombatController brainBehaviour)
        {
            _hitInvulnerabilityProvider = null;
            this.ClearHitTracking();
            base.OnUnbound(brainBehaviour);
        }
    }
}


