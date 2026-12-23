using System.Collections;
using UnityEngine;

namespace FlameOfTheLost
{
    public sealed class CharacterCombatAttackExecutionHandler : CharacterCombatSubBehaviourBase
    {
        // --- Runtime ---
        private RuntimeCombatAttack _activeAttack;
        private Coroutine _routine;
        private bool _preparing;
        private bool _finishing;

        [Header("Runtime - Observation")]
        [SerializeField] private bool _isInAttackWindow;
        [SerializeField] private uint _attackSequence;
        [SerializeField] private float _attackStartedTime;
        [SerializeField] private float _attackHitboxActivationTime;
        [SerializeField] private float _attackExpectedEndTime;
        public bool IsInAttackWindow => _isInAttackWindow;
        public uint AttackSequence => _attackSequence;
        public float AttackStartedTime => _attackStartedTime;
        public float AttackHitboxActivationTime => _attackHitboxActivationTime;
        public float AttackExpectedEndTime => _attackExpectedEndTime;
        public AttackSide LastAttackSide { get; private set; }
        public SkillStyle ObservableAttackStyle => _activeAttack?.Skill.Style ?? SkillStyle.Default;

        internal bool TryExecute(RuntimeWeapon weapon, SkillProfile profile, AttackSide side)
        {
            if (!this.EnsureBound() || this.CombatController.IsCombatIncapacitated || _preparing || _finishing || _activeAttack != null) return false;
            if (weapon?.Profile == null || profile == null || this.CharacterRootController?.VisualController == null) return false;
            if (this.CombatController.CombatResourcesHandler == null || this.CombatController.CombatLoadoutController == null) return false;

            RuntimeSkill skill = new RuntimeSkill(profile, weapon.Profile, profile.DefaultProvisionType, this.gameObject,this.CharacterRootController.CharacterType, this.CharacterRootController.VisualController.AttackAnimationProfile?.GetOrNull(profile, weapon.Profile));
            if (skill.AttackAnimationClipHitboxSetProfile == null || (skill.Style != SkillStyle.Melee && skill.Style != SkillStyle.Ranged))
            {
                Debug.LogWarning($"[{this.CharacterName}] Missing attack animation or unsupported skill style: {profile.name}.", this);
                return false;
            }

            if (skill.Style == SkillStyle.Melee && (profile is not MeleeSkillProfile || this.CombatController.MeleeHitboxController == null || !this.CombatController.MeleeHitboxController.IsConfigured)) return false;

            var attack = new RuntimeCombatAttack(skill, side, this.CombatController.Generation);

            var loadout = this.CombatController.CombatLoadoutController;

            _preparing = true;
            try
            {
                if (skill.Style == SkillStyle.Ranged)
                {
                    if (profile is not RangedSkillProfile ranged || ranged.ProjectileCount <= 0) return false;
                    if (!loadout.TryResolveProjectileForRangedSkill(ranged, out var projectile)) return false;
                    if (projectile.ProjectilePrefab == null) return false;
                    if (projectile.ProjectilePrefab.GetComponent<Rigidbody2D>() == null || projectile.ProjectilePrefab.GetComponentInChildren<ProjectileHitboxController>(true) == null) return false;

                    attack.Projectile = projectile;
                    if (ranged.CostProjectile)
                    {
                        if (!loadout.TryConsumeProjectileForRangedSkill(ranged, out var receipt)) return false;

                        attack.ProjectileCost = receipt;
                        attack.Projectile = receipt.Projectile;
                    }
                }

                if (this.CombatController.IsCombatIncapacitated || !this.CombatController.IsCurrent(attack))
                {
                    this.RefundUnreleasedProjectile(attack);
                    return false;
                }

                if (!this.CombatController.CombatResourcesHandler.TryPayAttackCost(attack))
                {
                    this.RefundUnreleasedProjectile(attack);
                    return false;
                }

                // Payment can synchronously cause death or rebirth.
                if (this.CombatController.IsCombatIncapacitated || !this.CombatController.IsCurrent(attack))
                {
                    if (this.CombatController.IsCurrent(attack))
                    {
                        this.CombatController.CombatResourcesHandler.ResolveInterrupted(attack);
                    }
                    this.RefundUnreleasedProjectile(attack);
                    return false;
                }

                _activeAttack = attack;
                this.LastAttackSide = side;
                this.CombatController.CombatAimingHandler?.PrepareAimingForAttack();
                if (!this.IsExecuting(attack)) return false;

                this.CharacterRootController.VisualController.TriggerAttack(skill, weapon.Profile, side);
                if (!this.IsExecuting(attack)) return false;

                Coroutine routine = this.StartCoroutine(this.ExecuteWindow(attack));
                if (this.IsExecuting(attack)) _routine = routine;
                return attack.WindowStarted && !this.CombatController.IsCombatIncapacitated;
            }
            finally
            {
                _preparing = false;
            }
        }

        private bool IsExecuting(RuntimeCombatAttack attack) => _activeAttack == attack && this.CombatController.IsCurrent(attack) && !this.CombatController.IsCombatIncapacitated;

        private IEnumerator ExecuteWindow(RuntimeCombatAttack attack)
        {
            this.StartWindow();

            if (!this.IsExecuting(attack)) yield break;

            var timing = attack.Skill.AttackAnimationClipHitboxSetProfile;
            float duration = Mathf.Max(0f, timing.AttackWindowDuration);

            float delay = Mathf.Clamp(timing.HitboxActivationDelay, 0f, duration);
            if (delay > 0f) yield return new WaitForSeconds(delay);

            if (!this.IsExecuting(attack)) yield break;

            if (attack.Skill.Style == SkillStyle.Melee && delay < duration)
            {
                this.ActivateMelee(attack);
            }

            if (!this.IsExecuting(attack)) yield break;

            if (duration > delay) yield return new WaitForSeconds(duration - delay);

            if (!this.IsExecuting(attack)) yield break;

            _routine = null;

            this.CompleteWindow();
        }

        internal void StartWindow()
        {
            var attack = _activeAttack;
            if (attack == null || !this.IsExecuting(attack) || attack.WindowStarted || _finishing) return;

            attack.WindowStarted = true;

            _isInAttackWindow = true;

            unchecked 
            {
                _attackSequence++; 
            }

            _attackStartedTime = Time.time;

            float duration = Mathf.Max(0f, attack.Skill.AttackAnimationClipHitboxSetProfile.AttackWindowDuration);
            float activation = attack.Skill.Style == SkillStyle.Ranged 
                ? duration 
                : Mathf.Clamp(attack.Skill.AttackAnimationClipHitboxSetProfile.HitboxActivationDelay, 0f, duration);

            _attackHitboxActivationTime = _attackStartedTime + activation;
            _attackExpectedEndTime = _attackStartedTime + duration;

            this.CombatController.CombatAimingHandler?.ResolveOnAttackWindowStart();

            // An aiming callback may have interrupted the attack or changed the Character's life state.
            if (!this.IsExecuting(attack)) return;

            this.CombatController.CombatStatusEffectHandler?.ApplySkillStatusEffectsToSelf(attack.Skill, SkillStatusEffectTriggerType.OnAttackStart);
        }

        internal void CompleteWindow()
        {
            var attack = _activeAttack;
            if (attack == null || !attack.WindowStarted || _finishing) return;
            if (!this.IsExecuting(attack)) 
            {
                this.Interrupt(); 
                return; 
            }

            _finishing = true;
            try
            {
                this.StopRunningCoroutine();
                // Keep attack ownership until completion, including synchronous callbacks.
                if (attack.Skill.Style == SkillStyle.Melee)
                {
                    this.CombatController.MeleeHitboxController?.DisableHitbox();
                }
                else
                {
                    this.FireRanged(attack);
                }

                if (!this.IsExecuting(attack))
                {
                    this.ResolveInterruptedAttack(attack);
                    return;
                }

                if (attack.Skill.Style == SkillStyle.Ranged && !attack.ReleasedProjectile)
                {
                    this.ResolveInterruptedAttack(attack);
                    return;
                }

                this.CombatController.CombatResourcesHandler?.ResolveWindowEnded(attack);

                if (this.IsExecuting(attack))
                {
                    this.CombatController.CombatStatusEffectHandler?.ApplySkillStatusEffectsToSelf(attack.Skill, SkillStatusEffectTriggerType.OnAttackEnd);
                }
            }
            finally
            {
                this.Finish(attack);
                _finishing = false;
            }
        }

        internal void Interrupt()
        {
            var attack = _activeAttack;
            if (attack == null || _finishing) return;

            _finishing = true;
            try
            {
                this.StopRunningCoroutine();
                this.ResolveInterruptedAttack(attack);
            }
            finally
            {
                this.Finish(attack);
                _finishing = false;
            }
        }

        private void ResolveInterruptedAttack(RuntimeCombatAttack attack)
        {
            this.CombatController.MeleeHitboxController?.DisableHitbox();

            if (this.CombatController.IsCurrent(attack))
            {
                this.CombatController.CombatResourcesHandler?.ResolveInterrupted(attack);
                this.RefundUnreleasedProjectile(attack);
            }
        }

        private void RefundUnreleasedProjectile(RuntimeCombatAttack attack)
        {
            if (attack.ReleasedProjectile || attack.ProjectileCost == null) return;

            var receipt = attack.ProjectileCost;
            attack.ProjectileCost = null;
            this.CombatController.CombatLoadoutController?.RefundProjectileCost(receipt);
        }

        private void Finish(RuntimeCombatAttack attack)
        {
            if (_activeAttack == attack)
            {
                _activeAttack = null;
                _isInAttackWindow = false;
                this.CombatController.CombatAimingHandler?.ResolveOnAttackWindowEnd();
            }
            attack.ExecutionFinished = true;
            this.CombatController.TryFinalizeAttack(attack);
        }

        private void StopRunningCoroutine()
        {
            var routine = _routine;

            _routine = null;

            if (routine != null)
            {
                this.StopCoroutine(routine);
            }
        }

        internal void ResetExecution()
        {
            this.StopRunningCoroutine();
            if (_activeAttack != null)
            {
                _activeAttack.Retired = true;
            }

            _activeAttack = null;

            _isInAttackWindow = false;

            this.CombatController?.MeleeHitboxController?.DisableHitbox();
            this.CombatController?.CombatAimingHandler?.ClearAimingStateAfterCharacterRefresh();
        }

        private void OnDisable()
        {
            if (this.IsBound) this.Interrupt();
        }

        protected override void OnUnbinding(CharacterCombatController brainBehaviour)
        {
            this.ResetExecution();
            base.OnUnbinding(brainBehaviour);
        }

        private HitboxActivationContext BuildPayload(RuntimeCombatAttack attack, Transform origin)
        {
            var brain = this.CombatController;
            return new HitboxActivationContext
            {
                DamageAmount = attack.Skill.DamageAmount,
                DamageMultiplier = brain.DamageMultiplier,
                DamageAdditive = brain.DamageAdditive,
                KnockbackForce = attack.Skill.KnockbackForce,
                KnockbackMultiplier = brain.KnockbackMultiplier,
                KnockbackAdditive = brain.KnockbackAdditive,
                AttackOrigin = origin,
                SourceFaction = this.CharacterRootController.Faction
            };
        }

        private void ActivateMelee(RuntimeCombatAttack attack)
        {
            var hitbox = this.CombatController.MeleeHitboxController;
            if (hitbox == null) return;

            hitbox.BindHitContext(this.CombatController, attack);
            hitbox.ConfigureHarvestDamage(new RuntimeHarvestDamage(attack.Skill.Profile.HarvestDamage));
            hitbox.EnableHitbox(this.BuildPayload(attack, this.CharacterRootController.transform), attack.Side);
        }

        private void FireRanged(RuntimeCombatAttack attack)
        {
            if (attack.Skill.Profile is not RangedSkillProfile ranged || attack.Projectile?.ProjectilePrefab == null) return;

            Transform anchor = this.CombatController.GetRangedAnchor();

            Vector2 baseline = this.CombatController.CombatAimingHandler != null 
                ? this.CombatController.CombatAimingHandler.GetCurrentAttackDirection() 
                : (Vector2)anchor.right;

            if (baseline.sqrMagnitude < 0.0001f)
            {
                baseline = Vector2.right;
            }
            baseline.Normalize();

            // One snapshot per volley. The payload origin remains independent from shooter motion.
            var payload = this.BuildPayload(attack, null);

            float firstAngle = -0.5f * ranged.ProjectileAngleStep * (ranged.ProjectileCount - 1);

            for (int i = 0; i < ranged.ProjectileCount && this.IsExecuting(attack); i++)
            {
                Vector2 direction = baseline.Rotate(firstAngle + i * ranged.ProjectileAngleStep);
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                var projectileObject = Instantiate(attack.Projectile.ProjectilePrefab, anchor.position, Quaternion.Euler(0f, 0f, angle));
                var hitbox = projectileObject.GetComponentInChildren<ProjectileHitboxController>(true);
                var body = projectileObject.GetComponent<Rigidbody2D>();
                if (hitbox == null || !hitbox.IsConfigured || body == null)
                {
                    UnityEngine.Object.Destroy(projectileObject);
                    continue;
                }

                ProjectileLayerUtility.ApplyOwnerMeta(projectileObject, this.CharacterRootController.gameObject);

                hitbox.BindHitContext(this.CombatController, attack);
                hitbox.ConfigureHarvestDamage(new RuntimeHarvestDamage(attack.Skill.Profile.HarvestDamage));
                payload.AttackOrigin = projectileObject.transform;
                hitbox.EnableHitbox(payload, attack.Side);
                body.linearVelocity = direction * ranged.ProjectileSpeed;
                attack.ReleasedProjectile = true;
            }
        }
    }
}
