using UnityEngine;

namespace FlameOfTheLost
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class AreaHitboxController : HitboxController
    {
        // --- References ---
        private Collider2D _areaCollider;

        // --- Runtime ---
        private float _lifetime;
        private float _elapsedTime;

        protected override bool AllowMultipleTargetsPerEnableWindow => true;

        // --- Unity Callbacks ---
        private void FixedUpdate()
        {
            if (!this.IsActive) return;

            // Check before accumulating the next fixed step, so a short-lived area can survive a physics step.
            if (_elapsedTime >= _lifetime)
            {
                this.DisableHitbox();

                UnityEngine.Object.Destroy(this.gameObject);

                return;
            }

            _elapsedTime += Time.fixedDeltaTime;
        }

        // --- Public APIs ---
        public bool TryActivateArea(AreaSkillProfile profile, HitboxActivationContext payload, AttackSide attackSide, GameObject owner)
        {
            if (profile == null || this.IsActive || !this.isActiveAndEnabled) return false;

            if (!this.IsConfigured) return false;

            if (profile.ColliderConfiguration == null) return false;

            Rigidbody2D body = this.GetComponent<Rigidbody2D>();
            if (body == null || !body.simulated) return false;

            // Configure shape without activating it.
            _areaCollider = profile.ColliderConfiguration.ConfigureCollider(this.gameObject, forceTrigger: true, enableOnCompletion: false);

            if (_areaCollider == null) return false;

            _lifetime = profile.HitboxLifetime;
            _elapsedTime = 0f;

            // Temporarily reuse existing owner-specific projectile collision layers.
            ProjectileLayerUtility.ApplyOwnerMeta(this.gameObject, owner);

            // Configure payload and register with RuntimeCombatAttack.
            base.EnableHitbox(payload, attackSide);

            if (!this.IsActive) return false;

            // Enable physical detection only after configuration.
            _areaCollider.enabled = true;

            return true;
        }

        public override void DisableHitbox()
        {
            if (_areaCollider != null)
            {
                _areaCollider.enabled = false;
            }

            base.DisableHitbox();
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            foreach (Collider2D collider in this.GetComponents<Collider2D>())
            {
                collider.enabled = false;
            }
        }
    }
}