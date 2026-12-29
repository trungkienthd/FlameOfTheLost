using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [RequireComponent(typeof(DamageDealingHandler), typeof(KnockbackDealingHandler))]
    public abstract class HitboxController : FOTLMonoBehaviour, IDamager, IDamageConfigurator, IHitFilter, IHitPostProcessor
    {
        // --- References ---
        [Header("References (HitboxController) - Sub-Behaviours")]
        [SerializeField] private DamageDealingHandler _damageDealingHandler;
        [SerializeField] private KnockbackDealingHandler _knockbackDealingHandler;
        protected DamageDealingHandler DamageDealingHandler => _damageDealingHandler;
        protected KnockbackDealingHandler KnockbackDealingHandler => _knockbackDealingHandler;

        [Header("References (HitboxController) - Harvesting")]
        [SerializeField] private HarvestDamageSourceProvider _harvestDamageSourceProvider;
        protected HarvestDamageSourceProvider HarvestDamageSourceProvider => _harvestDamageSourceProvider;

        // --- Runtime ---
        [Header("Runtime (HitboxController) - States")]
        [SerializeField] private bool _isActive;
        [SerializeField] private bool _hasConfirmedHit;
        [SerializeField] private bool _hasDisabledWithoutHit;
        protected bool IsActive 
        {
            get => _isActive;
            set => _isActive = value; 
        }
        protected bool HasConfirmedHit
        {
            get => _hasConfirmedHit; 
            set => _hasConfirmedHit = value; 
        }
        protected bool HasDisabledWithoutHit 
        {
            get => _hasDisabledWithoutHit; 
            set => _hasDisabledWithoutHit = value;
        }
        protected abstract bool AllowMultipleTargetsPerEnableWindow
        {
            get; 
        }

        private readonly HashSet<int> _hitTargetIds = new();
        protected HashSet<int> HitTargetIDs => _hitTargetIds;

        private CharacterCombatController _attackerCombatController;
        private RuntimeCombatAttack _attack;
        protected RuntimeSkill ActiveRuntimeSkill => _attack?.Skill;

        public bool IsConfigured => this.DamageDealingHandler != null && this.KnockbackDealingHandler != null && this.DamageDealingHandler.IsBound && this.KnockbackDealingHandler.IsBound;
        public int EffectiveDamageAmount => this.DamageDealingHandler != null ? this.DamageDealingHandler.EffectiveDamageAmount : 0;
        public float EffectiveKnockbackForce => this.KnockbackDealingHandler != null ? this.KnockbackDealingHandler.EffectiveKnockbackForce : 0f;

        public CharacterFaction SourceCharacterFaction 
        {
            get; 
            private set; 
        }
        public CharacterRootController SourceCharacter 
        {
            get;
            private set; 
        }
        public Transform OriginTransform 
        {
            get;
            private set; 
        }

        public Vector2? KnockbackDirectionOverride
        {
            get;
            private set;
        }

        // --- Public APIs ---
        //  1. Interfaces' implementation
        public void SetDamageAmount(int value) => _damageDealingHandler?.ConfigureDamage(value);
        public void SetKnockbackForce(float force) => _knockbackDealingHandler?.ConfigureKnockback(force);
        public void SetOrigin(Transform origin) => this.OriginTransform = origin != null ? origin : this.transform;
        public void SetSourceCharacterFaction(CharacterFaction faction) => this.SourceCharacterFaction = faction;
        public void SetSourceCharacterRootController(CharacterRootController sourceCharacter) => this.SourceCharacter = sourceCharacter;
        public bool CanHit(IDamageable target) => this.IsActive && this.IsConfigured && _damageDealingHandler.CanHit(target);
        public void OnSuccessfulHit() 
        {
        }

        public virtual void BindHitContext(CharacterCombatController attackerCombatController, RuntimeCombatAttack attack)
        {
            if (this.IsActive) this.DisableHitbox();
            _attackerCombatController = attackerCombatController;
            _attack = attack;
        }

        public virtual void ClearHitContext()
        {
            _attackerCombatController = null;
            _attack = null;
        }

        public bool TryRegisterHitTarget(UnityEngine.Object target)
        {
            if (!this.IsActive || target == null) return false;
            if (!this.AllowMultipleTargetsPerEnableWindow && this.HasConfirmedHit) return false;

            return this.HitTargetIDs.Add(target.GetInstanceID());
        }

        public virtual void NotifyHitConfirmed(UnityEngine.Object target, CharacterRootController characterTarget)
        {
            if (!this.IsActive || target == null) return;

            this.HasConfirmedHit = true;

            if (_attackerCombatController != null)
            {
                _attackerCombatController.OnHitConfirmedFromHitbox(_attack, target, characterTarget, this.gameObject);
            }
        }

        public void NotifyHitboxDisabledWithoutHit()
        {
            // The final result is reported exactly once by DisableHitbox, not independently.
            if (this.IsActive && !this.HasConfirmedHit) this.HasDisabledWithoutHit = true;
        }

        public virtual void EnableHitbox(HitboxActivationContext payload, AttackSide attackSideType)
        {
            if (!this.IsConfigured)
            {
                Debug.LogError($"[{this.gameObject.name}] Hitbox dealing handlers are missing or unbound.", this);
                return;
            }
            if (this.IsActive)
            {
                Debug.LogWarning($"[{this.gameObject.name}] Hitbox is already active.", this);
                return;
            }

            this.HasConfirmedHit = false;
            this.HasDisabledWithoutHit = false;
            this.HitTargetIDs.Clear();

            this.DamageDealingHandler.ConfigureDamage(payload.DamageAmount, payload.DamageMultiplier ?? 1f, payload.DamageAdditive);
            this.KnockbackDealingHandler.ConfigureKnockback(payload.KnockbackForce, payload.KnockbackMultiplier ?? 1f, payload.KnockbackAdditive);

            this.SetOrigin(payload.AttackOrigin);
            this.SetSourceCharacterFaction(payload.SourceFaction);
            this.SetSourceCharacterRootController(_attackerCombatController != null ? _attackerCombatController.GetCharacter() : null);
            this.KnockbackDirectionOverride = payload.KnockbackDirectionOverride;

            this.IsActive = true;

            if (_attackerCombatController != null)
            {
                _attackerCombatController.OnHitboxActivated(_attack);
            }
        }

        public virtual Vector2 ResolveKnockbackDirection(Vector2 targetPosition, Rigidbody2D sourceBody)
        {
            if (this.KnockbackDirectionOverride.HasValue) return this.KnockbackDirectionOverride.Value.normalized;

            if (this.OriginTransform == null) return Vector2.zero;

            return (targetPosition - (Vector2)this.OriginTransform.position).normalized;
        }

        public virtual void DisableHitbox()
        {
            if (!this.IsActive) return;
            this.NotifyHitboxDisabledWithoutHit();
            this.IsActive = false;

            var brain = _attackerCombatController;
            var attack = _attack;
            this.ClearHarvestDamage();
            this.ClearHitContext();
            this.HitTargetIDs.Clear();
            if (brain != null) brain.OnHitboxEnded(attack);
        }

        public void ConfigureHarvestDamage(RuntimeHarvestDamage runtimeHarvestDamage)
            => this.HarvestDamageSourceProvider?.ConfigureHarvestDamage(runtimeHarvestDamage);

        public void ClearHarvestDamage() => this.HarvestDamageSourceProvider?.ClearHarvestDamage();

        // Also covers external projectile destruction or pooling.
        protected virtual void OnDisable() => this.DisableHitbox();

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.DamageDealingHandler == null) _damageDealingHandler = this.GetComponent<DamageDealingHandler>();
            if (this.KnockbackDealingHandler == null) _knockbackDealingHandler = this.GetComponent<KnockbackDealingHandler>();
            if (this.HarvestDamageSourceProvider == null) _harvestDamageSourceProvider = this.GetComponent<HarvestDamageSourceProvider>();
        }

        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();
            if (this.DamageDealingHandler == null || this.KnockbackDealingHandler == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] Missing hitbox dealing handler(s).", this);
            }
        }
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            this.DamageDealingHandler?.Bind(this);
            this.KnockbackDealingHandler?.Bind(this);
        }
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            this.IsActive = false;
            this.HasConfirmedHit = false;
            this.HasDisabledWithoutHit = false;
            this.HitTargetIDs.Clear();

            this.ClearHarvestDamage();

            var collider = this.GetComponent<Collider2D>();
            if (collider != null) collider.isTrigger = true;
        }
        protected override void CleanupStates()
        {
            this.DisableHitbox();

            base.CleanupStates();
        }
        protected override void UnbindInternalReferences()
        {
            this.KnockbackDealingHandler?.Unbind(this);
            this.DamageDealingHandler?.Unbind(this);

            base.UnbindInternalReferences();
        }
    }
}

