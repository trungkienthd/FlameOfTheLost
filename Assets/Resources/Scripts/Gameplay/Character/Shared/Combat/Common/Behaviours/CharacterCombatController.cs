using UnityEngine;

namespace FlameOfTheLost
{
    [RequireComponent(typeof(CharacterCombatResourcesHandler), typeof(CharacterCombatStatusEffectApplicationHandler), typeof(CharacterCombatAttackExecutionHandler))]
    public class CharacterCombatController : CharacterConfiguredBehaviourBase<CharacterCombatConfig>,
        ICharacterRefreshable, 
        ICharacterDeathDisableable, 
        ICharacterIncapacitationHandler,
        IStatusEffectFlagConsumer,
        IStatusEffectStatModifierMultiplierConsumer, 
        IStatusEffectStatModifierAdditiveConsumer
    {
        [Header("References - Sub-Behaviours")]
        [SerializeField] private CharacterCombatAttackExecutionHandler          _attackExecutionHandler;
        [SerializeField] private CharacterCombatResourcesHandler                _combatResourcesHandler;
        [SerializeField] private CharacterCombatAimingHandler                   _combatAimingHandler;
        [SerializeField] private CharacterCombatStatusEffectApplicationHandler  _combatStatusEffectHandler;
        [SerializeField] private CharacterCombatHitReceivingHandler             _hitReceivingHandler;
        [SerializeField] private DamageReceivingHandler                         _damageReceivingHandler;
        [SerializeField] private KnockbackReceivingHandler                      _knockbackReceivingHandler;
        [SerializeField] private CharacterCombatLoadoutController               _combatLoadoutController;
        internal CharacterCombatAttackExecutionHandler          AttackExecutionHandler      => _attackExecutionHandler;
        public CharacterCombatResourcesHandler                  CombatResourcesHandler      => _combatResourcesHandler;
        public CharacterCombatAimingHandler                     CombatAimingHandler         => _combatAimingHandler;
        public CharacterCombatStatusEffectApplicationHandler    CombatStatusEffectHandler   => _combatStatusEffectHandler;
        public CharacterCombatHitReceivingHandler               HitReceivingHandler         => _hitReceivingHandler;
        public DamageReceivingHandler                           DamageReceivingHandler      => _damageReceivingHandler;
        public KnockbackReceivingHandler                        KnockbackReceivingHandler   => _knockbackReceivingHandler;
        internal CharacterCombatLoadoutController               CombatLoadoutController     => _combatLoadoutController;

        [Header("References - Execution")]
        [SerializeField] private MeleeHitboxController _meleeHitboxController;
        [SerializeField] private Transform _rangedAnchorDown;
        [SerializeField] private Transform _rangedAnchorSide;
        [SerializeField] private Transform _rangedAnchorUp;
        public MeleeHitboxController MeleeHitboxController => _meleeHitboxController;
        private Transform RangedAnchorDown   => _rangedAnchorDown;
        private Transform RangedAnchorSide   => _rangedAnchorSide;
        private Transform RangedAnchorUp     => _rangedAnchorUp;

        [Header("Runtime - Restrictions")]
        [SerializeField] private bool _cannotAttack;
        [SerializeField] private bool _cannotCastSpecialSkill;
        [SerializeField] private bool _ignoreAttackLock;
        [SerializeField] private bool _isDeathDisabled;
        public bool IsDeathDisabled => _isDeathDisabled;
        public bool IsCombatIncapacitated => this.IsDeathDisabled || (this.CharacterRootController != null && this.CharacterRootController.IsIncapacitated);
        public bool IsAttackLocked => this.IsCombatIncapacitated || (_cannotAttack && !_ignoreAttackLock);
        public bool IsSpecialAttackLocked => this.IsCombatIncapacitated || ((_cannotAttack || _cannotCastSpecialSkill) && !_ignoreAttackLock);

        // Attack-local state has a single owner, the execution handler; consumers continue to call the Brain.
        public bool IsInAttackWindow => this.AttackExecutionHandler != null && this.AttackExecutionHandler.IsInAttackWindow;
        public AttackSide LastAttackSide => this.AttackExecutionHandler != null ? this.AttackExecutionHandler.LastAttackSide : AttackSide.Left;
        public uint AttackSequence => this.AttackExecutionHandler != null ? this.AttackExecutionHandler.AttackSequence : 0;
        public float AttackStartedTime => this.AttackExecutionHandler != null ? this.AttackExecutionHandler.AttackStartedTime : 0f;
        public float AttackHitboxActivationTime => this.AttackExecutionHandler != null ? this.AttackExecutionHandler.AttackHitboxActivationTime : 0f;
        public float AttackExpectedEndTime => this.AttackExecutionHandler != null ? this.AttackExecutionHandler.AttackExpectedEndTime : 0f;
        public bool HasObservableAttack => !this.IsCombatIncapacitated && this.IsInAttackWindow && this.ObservableAttackStyle != SkillStyle.Self;
        public SkillStyle ObservableAttackStyle => this.AttackExecutionHandler != null ? this.AttackExecutionHandler.ObservableAttackStyle : SkillStyle.Default;
        public float TimeUntilExpectedHitboxActivation => this.HasObservableAttack ? Mathf.Max(0f, this.AttackHitboxActivationTime - Time.time) : 0f;

        public bool DidLastAttackWindowComplete => this.AttackExecutionHandler != null && this.AttackExecutionHandler.DidLastAttackWindowComplete;

        // Snapshot the attacker's current offensive aggregates at hitbox activation.
        internal float DamageMultiplier { get; private set; } = 1f;
        internal float DamageAdditive { get; private set; }
        internal float KnockbackMultiplier { get; private set; } = 1f;
        internal float KnockbackAdditive { get; private set; }
        private uint _generation;
        internal uint Generation => _generation;

        // --- Configs ---
        // Config forwarding retained for aiming consumers.
        public bool AimingOverridesFacing => this.Config == null || this.Config.AimingOverridesFacing;
        public bool LockFacingDuringActiveFrames => this.Config == null || this.Config.LockFacingDuringActiveFrames;
        public FacingSnapType FacingSnapType => this.Config != null ? this.Config.FacingSnapType : FacingSnapType.FourWay;
        public bool EightWaySnap => this.Config != null ? this.Config.EightWaySnap : false;
        public float DeadzoneRadius => this.Config != null ? this.Config.DeadzoneRadius : 0.1f;
        public float ComboTurnAllowanceDegree => this.Config != null ? this.Config.ComboTurnAllowanceDegree : 50f;
        public float MaxAimVectorLength => this.Config != null ? this.Config.MaxAimVectorLength : 0f;

        // --- Public & Internal APIs ---
        public bool TryDoNormalAttack(AttackSide attackSideType = AttackSide.Left)
        {
            if (this.IsAttackLocked || this.AttackExecutionHandler == null) return false;

            RuntimeWeapon weapon = this.CombatLoadoutController?.ActiveEquippedRuntimeWeapon;

            return this.AttackExecutionHandler.TryExecute(weapon, weapon?.NormalSkill, attackSideType);
        }
        public bool TryDoNormalAttack(Vector2 targetPosition, AttackSide attackSideType = AttackSide.Left)
        {
            if (this.IsAttackLocked || this.AttackExecutionHandler == null) return false;

            RuntimeWeapon weapon = this.CombatLoadoutController?.ActiveEquippedRuntimeWeapon;

            return this.AttackExecutionHandler.TryExecute(weapon, weapon?.NormalSkill, attackSideType, targetPosition);
        }

        public bool TryDoSpecialAttack(AttackSide attackSideType = AttackSide.Left)
        {
            if (this.IsSpecialAttackLocked || this.AttackExecutionHandler == null) return false;

            RuntimeWeapon weapon = this.CombatLoadoutController?.ActiveEquippedRuntimeWeapon;

            return this.AttackExecutionHandler.TryExecute(weapon, weapon?.ActiveSpecialSkill, attackSideType);
        }
        public bool TryDoSpecialAttack(Vector2 targetPosition, AttackSide attackSideType = AttackSide.Left)
        {
            if (this.IsSpecialAttackLocked || this.AttackExecutionHandler == null) return false;

            RuntimeWeapon weapon = this.CombatLoadoutController?.ActiveEquippedRuntimeWeapon;

            return this.AttackExecutionHandler.TryExecute(weapon, weapon?.ActiveSpecialSkill, attackSideType, targetPosition);
        }

        public void OnAttackWindowStart() => this.AttackExecutionHandler?.StartWindow();
        public void OnAttackWindowEnd() => this.AttackExecutionHandler?.CompleteWindow();
        public void OnAttackWindowInterrupt() => this.AttackExecutionHandler?.Interrupt();
        public void CancelCombatForIncapacitation() => this.AttackExecutionHandler?.Interrupt();
        public CharacterRootController GetCharacterRootController() => this.CharacterRootController;

        internal Transform GetRangedAnchor()
        {
            var facing = this.CharacterRootController?.VisualController?.FacingStatus ?? CharacterFacingStatus.Down;
            Transform anchor = facing == CharacterFacingStatus.Up ? _rangedAnchorUp : facing == CharacterFacingStatus.Side ? _rangedAnchorSide : _rangedAnchorDown;
            return anchor != null ? anchor : this.transform;
        }

        internal bool IsCurrent(RuntimeCombatAttack attack) => attack != null && !attack.Retired && attack.Generation == _generation && !this.IsDeathDisabled;

        internal void OnHitboxActivated(RuntimeCombatAttack attack)
        {
            if (this.IsCurrent(attack)) attack.PendingHitboxes++;
        }

        internal void OnHitConfirmedFromHitbox(RuntimeCombatAttack attack, UnityEngine.Object hitTarget, CharacterRootController characterTarget, GameObject hitboxGameObject)
        {
            if (!this.IsCurrent(attack) || hitTarget == null || hitboxGameObject == null) return;

            attack.HasConfirmedHit = true;

            this.CombatResourcesHandler?.ResolveOnHitConfirmed(attack);

            bool applySelf = characterTarget != null || new RuntimeHarvestDamage(attack.Skill.Profile.HarvestDamage).TriggerSelfOnHitStatusEffects;
            if (applySelf)
            {
                this.CombatStatusEffectHandler?.ApplyAttackEffectsOnHit(attack, hitTarget.GetInstanceID(), characterTarget, true);
            }

            if (characterTarget != null)
            {
                this.CombatStatusEffectHandler?.ApplyAttackEffectsOnHit(attack, characterTarget.GetInstanceID(), characterTarget, false);
            }
        }

        internal void OnHitboxEnded(RuntimeCombatAttack attack)
        {
            if (!this.IsCurrent(attack)) return;

            attack.PendingHitboxes = Mathf.Max(0, attack.PendingHitboxes - 1);
            this.TryFinalizeAttack(attack);
        }

        internal void TryFinalizeAttack(RuntimeCombatAttack attack)
        {
            if (!this.IsCurrent(attack) || !attack.ExecutionFinished || attack.PendingHitboxes != 0) return;

            this.CombatResourcesHandler?.ResolveFinalOutcome(attack);
            this.CombatStatusEffectHandler?.ClearAttackTracking(attack);
            attack.Retired = true;
        }

        public void SetStatusEffectFlag(StatusEffectFlagTarget flagType, bool value)
        {
            switch (flagType)
            {
                case StatusEffectFlagTarget.CannotAttack: 
                    _cannotAttack = value; 
                    break;
                case StatusEffectFlagTarget.CannotCastSpecialSkill: 
                    _cannotCastSpecialSkill = value; 
                    break;
                case StatusEffectFlagTarget.IgnoreAttackLock: 
                    _ignoreAttackLock = value; 
                    break;
            }
        }

        public void SetStatusEffectStatModifierMultiplier(StatusEffectStatModifierTarget target, float multiplier)
        {
            if (target == StatusEffectStatModifierTarget.DamageDealt)
            {
                this.DamageMultiplier = Mathf.Max(0f, multiplier);
            }
            if (target == StatusEffectStatModifierTarget.KnockbackDealt)
            {
                this.KnockbackMultiplier = Mathf.Max(0f, multiplier);
            }
        }

        public void SetStatusEffectStatModifierAdditiveFlat(StatusEffectStatModifierTarget target, float additiveFlat)
        {
            if (target == StatusEffectStatModifierTarget.DamageDealt)
            {
                this.DamageAdditive = additiveFlat;
            }
            if (target == StatusEffectStatModifierTarget.KnockbackDealt)
            {
                this.KnockbackAdditive = additiveFlat;
            }
        }

        public int RefreshmentConfigurePriority => 40;
        public void RefreshCharacter(CharacterRefreshContext context)
        {
            this.ResetCombat();
            _isDeathDisabled = false;
            this.CombatLoadoutController?.RefreshLoadoutAfterCharacterRefreshment();
        }

        public int DeathDisablePriority => 30;
        public void DisableAfterCharacterDeath(CharacterDeathContext context)
        {
            _isDeathDisabled = true;
            this.ResetCombat();
        }

        public int IncapacitationPriority => 30;
        public void SuspendForIncapacitation(CharacterIncapacitationContext context) => this.CancelCombatForIncapacitation();
        public void ResumeAfterIncapacitation(CharacterIncapacitationContext context) { }

        private void ResetCombat()
        {
            unchecked 
            {
                _generation++; 
            }

            this.AttackExecutionHandler?.ResetExecution();

            this.CombatResourcesHandler?.ClearCombatReservationsAfterCharacterRefreshment();
            this.CombatStatusEffectHandler?.ClearRuntimeTrackingAfterCharacterRefreshment();

            _hitReceivingHandler?.ClearHitTracking();
        }

        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();
            if (this.AttackExecutionHandler     == null) _attackExecutionHandler    = this.GetComponent<CharacterCombatAttackExecutionHandler>();
            if (this.CombatResourcesHandler     == null) _combatResourcesHandler    = this.GetComponent<CharacterCombatResourcesHandler>();
            if (this.CombatStatusEffectHandler  == null) _combatStatusEffectHandler = this.GetComponent<CharacterCombatStatusEffectApplicationHandler>();
            if (this.CombatAimingHandler        == null) _combatAimingHandler       = this.GetComponentInChildren<CharacterCombatAimingHandler>(true);
            if (this.HitReceivingHandler        == null) _hitReceivingHandler       = this.GetComponentInChildren<CharacterCombatHitReceivingHandler>(true);

            if (this.DamageReceivingHandler     == null) _damageReceivingHandler    = this.GetComponentInChildren<DamageReceivingHandler>(true);
            if (this.KnockbackReceivingHandler  == null) _knockbackReceivingHandler = this.GetComponentInChildren<KnockbackReceivingHandler>(true);

            if (this.CombatLoadoutController == null) _combatLoadoutController = this.GetComponentInChildren<CharacterCombatLoadoutController>(true);

            if (this.MeleeHitboxController == null) _meleeHitboxController = this.GetComponentInChildren<MeleeHitboxController>(true);

            if (this.RangedAnchorDown   == null) _rangedAnchorDown = this.transform.Find("RangedAnchors/RangedAnchor_Down");
            if (this.RangedAnchorSide   == null) _rangedAnchorSide  = this.transform.Find("RangedAnchors/RangedAnchor_Side");
            if (this.RangedAnchorUp     == null) _rangedAnchorUp    = this.transform.Find("RangedAnchors/RangedAnchor_Up");
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();
            if (this.AttackExecutionHandler == null || this.CombatResourcesHandler == null || this.CombatStatusEffectHandler == null || this.CombatAimingHandler == null || this.HitReceivingHandler == null || this.DamageReceivingHandler == null || this.KnockbackReceivingHandler == null)
            {
                Debug.LogError($"[{this.CharacterName}] Combat is missing required Sub-Behaviours.", this);
            }

            if (this.MeleeHitboxController == null) Debug.LogError($"[{this.CharacterName}.{nameof(CharacterCombatController)}] Missing melee hitbox.", this);

            if (this.RangedAnchorDown == null || this.RangedAnchorSide == null || this.RangedAnchorUp == null) Debug.LogWarning($"[{this.CharacterName}] Missing ranged anchor(s).", this);
        }
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            this.CombatResourcesHandler?.Bind(this);
            this.CombatStatusEffectHandler?.Bind(this);
            this.CombatAimingHandler?.Bind(this);
            this.DamageReceivingHandler?.Bind(this);
            this.KnockbackReceivingHandler?.Bind(this);
            this.HitReceivingHandler?.Bind(this);
            this.AttackExecutionHandler?.Bind(this);
            this.CombatLoadoutController?.Bind(this);
        }
        protected override void CleanupStates()
        {
            this.ResetCombat();
            base.CleanupStates();
        }
        protected override void UnbindInternalReferences()
        {
            this.CombatLoadoutController?.Unbind(this);
            this.AttackExecutionHandler?.Unbind(this);
            this.HitReceivingHandler?.Unbind(this);
            this.KnockbackReceivingHandler?.Unbind(this);
            this.DamageReceivingHandler?.Unbind(this);
            this.CombatAimingHandler?.Unbind(this);
            this.CombatStatusEffectHandler?.Unbind(this);
            this.CombatResourcesHandler?.Unbind(this);

            base.UnbindInternalReferences();
        }
    }
}
