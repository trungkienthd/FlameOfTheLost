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

        [SerializeField] private bool _didLastAttackWindowComplete;
        public bool DidLastAttackWindowComplete => _didLastAttackWindowComplete;

        // --- Internal APIs ---
        internal bool TryExecute(RuntimeWeapon weapon, SkillProfile profile, AttackSide side, Vector2? explicitTargetPosition = null)
        {
            if (!this.EnsureBound()) return false;

            if (this.CombatController.IsCombatIncapacitated || _preparing || _finishing || _activeAttack != null) return false;

            if (weapon?.Profile == null || profile == null) return false;

            var visualController = this.CharacterRootController?.VisualController;
            if (visualController == null) return false;

            if (this.CombatController.CombatResourcesHandler == null || this.CombatController.CombatLoadoutController == null) return false;

            RuntimeSkill skill = new RuntimeSkill(profile, weapon.Profile, profile.DefaultProvisionType, this.gameObject, this.CharacterRootController.CharacterType, visualController.AttackAnimationProfile?.GetOrNull(profile, weapon.Profile));
            if (skill.AttackAnimationClipHitboxSetProfile == null)
            {
                Debug.LogWarning($"[{this.CharacterName}.{nameof(CharacterCombatController)}] Missing attack animation: {profile.name}.", this);
                return false;
            }

            if (!visualController.CanPrepareAttackAnimation(skill, side))
            {
                Debug.LogWarning($"[{this.CharacterName}.{nameof(CharacterCombatAttackExecutionHandler)}] Cannot prepare attack animation for '{profile.name}'.", this);
                return false;
            }

            var attack = new RuntimeCombatAttack(skill, side, this.CombatController.Generation);

            var loadout = this.CombatController.CombatLoadoutController;

            _preparing = true;
            try
            {
                if (!this.TryPrepareAttackStyle(attack, explicitTargetPosition)) return false;

                // The position provider may have invoked a synchronous callback that changed the character's life state.
                if (this.CombatController.IsCombatIncapacitated || !this.CombatController.IsCurrent(attack)) return false;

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
                this.CombatController.CombatAimingHandler?.PrepareAimingForAttack(attack);
                if (!this.IsExecuting(attack)) return false;

                bool animationTriggered = visualController.TryTriggerAttack(skill, weapon.Profile, side);

                if (!this.IsExecuting(attack)) return false;

                if (!animationTriggered)
                {
                    this.Interrupt();

                    return false;
                }

                Coroutine routine = this.StartCoroutine(this.ExecuteWindow(attack));

                if (this.IsExecuting(attack)) _routine = routine;

                return attack.WindowStarted && !this.CombatController.IsCombatIncapacitated;
            }
            finally
            {
                _preparing = false;
            }
        }

        private bool TryPrepareAttackStyle(RuntimeCombatAttack attack, Vector2? explicitTargetPosition)
        {
            switch (attack.Skill.Style)
            {
                case SkillStyle.Melee:
                    return attack.Skill.Profile is MeleeSkillProfile && this.CombatController.MeleeHitboxController != null && this.CombatController.MeleeHitboxController.IsConfigured;

                case SkillStyle.Ranged:
                    // Projectile resolution and ammunition payment remain in the existing TryExecute implementation.
                    return attack.Skill.Profile is RangedSkillProfile;

                case SkillStyle.Self:
                    return this.ValidateSelfSkill(attack.Skill);

                case SkillStyle.Area:
                    return this.TryPrepareAreaSkill(attack, explicitTargetPosition);

                default:
                    return false;
            }
        }

        private bool ValidateSelfSkill(RuntimeSkill skill)
        {
            if (skill.Profile is not SelfSkillProfile) return false;

            // Self Skills never produce hit confirmation.
            if (skill.ResourceCost.CostTriggerType == ResourceCostTriggerType.OnHitConfirmed)
            {
                Debug.LogWarning($"[{this.CharacterName}.{nameof(CharacterCombatController)}] Self Skills cannot use OnHitConfirmed resource costs.");
                return false;
            }

            bool hasValidApplication = false;

            var applications = skill.StatusEffectApplications;
            if (applications == null) return false;

            foreach (var application in applications)
            {
                if (application == null || !application.IsValid) continue;

                if (application.Receiver != SkillStatusEffectReceiverType.Self) return false;
                if (application.Trigger != SkillStatusEffectTriggerType.OnAttackStart && application.Trigger != SkillStatusEffectTriggerType.OnAttackEnd)
                {
                    return false;
                }

                hasValidApplication = true;
            }

            return hasValidApplication;
        }

        private bool TryPrepareAreaSkill(RuntimeCombatAttack attack, Vector2? explicitTargetPosition)
        {
            if (attack.Skill.Profile is not AreaSkillProfile area) return false;

            if (area.AreaHitboxPrefab == null) return false;
            if (!area.AreaHitboxPrefab.enabled || !area.AreaHitboxPrefab.gameObject.activeSelf) return false;
            if (area.ColliderConfiguration == null || !area.ColliderConfiguration.IsValid) return false;

            Rigidbody2D body = area.AreaHitboxPrefab.GetComponent<Rigidbody2D>();
            if (body == null || !body.simulated) return false;

            var aiming = this.CombatController.CombatAimingHandler;
            if (aiming == null) return false;
            if (!aiming.TryResolveTargetPosition(explicitTargetPosition, out Vector2 targetPosition)) return false;

            attack.TargetPosition = targetPosition;

            return true;
        }

        private bool IsExecuting(RuntimeCombatAttack attack) => _activeAttack == attack && this.CombatController.IsCurrent(attack) && !this.CombatController.IsCombatIncapacitated;

        private IEnumerator ExecuteWindow(RuntimeCombatAttack attack)
        {
            this.StartWindow();

            if (!this.IsExecuting(attack)) yield break;

            var timing = attack.Skill.AttackAnimationClipHitboxSetProfile;

            float duration = Mathf.Max(0f, timing.AttackWindowDuration);

            float delay = Mathf.Clamp(timing.HitboxActivationDelay, 0f, duration);

            // Self has no hitbox phase.
            // Ranged continues to release at window completion.
            if (attack.Skill.Style == SkillStyle.Self || attack.Skill.Style == SkillStyle.Ranged)
            {
                delay = duration;
            }

            if (delay > 0f) yield return new WaitForSeconds(delay);

            if (!this.IsExecuting(attack)) yield break;

            if (delay < duration)
            {
                switch (attack.Skill.Style)
                {
                    case SkillStyle.Melee:
                        this.ActivateMelee(attack);
                        break;

                    case SkillStyle.Area:
                        if (!this.ActivateArea(attack))
                        {
                            this.Interrupt();

                            yield break;
                        }

                        break;
                }
            }

            if (!this.IsExecuting(attack)) yield break;

            if (duration > delay) yield return new WaitForSeconds(duration - delay);

            if (!this.IsExecuting(attack)) yield break;

            _routine = null;

            this.CompleteWindow();
        }

        private bool ActivateArea(RuntimeCombatAttack attack)
        {
            if (attack.HasCommittedDelivery) return true;
            if (attack.Skill.Profile is not AreaSkillProfile area) return false;
            if (!attack.TargetPosition.HasValue) return false;

            if (!this.IsExecuting(attack)) return false;

            Vector2 targetPosition = attack.TargetPosition.Value;
            Vector2 sourcePosition = this.CharacterRootController.transform.position;

            Vector3 spawnPosition = new(targetPosition.x, targetPosition.y, 0f);

            AreaHitboxController hitbox = UnityEngine.Object.Instantiate(area.AreaHitboxPrefab, spawnPosition, Quaternion.identity);

            if (hitbox == null) return false;

            if (!this.IsExecuting(attack))
            {
                UnityEngine.Object.Destroy(hitbox.gameObject);
                return false;
            }

            var payload = this.BuildPayload(attack, hitbox.transform);

            // Direction from the selected position towards the caster.
            payload.KnockbackDirectionOverride = (sourcePosition - targetPosition).normalized;

            hitbox.BindHitContext(this.CombatController, attack);

            hitbox.ConfigureHarvestDamage(new RuntimeHarvestDamage(attack.Skill.Profile.HarvestDamage));

            bool activated = hitbox.TryActivateArea(area, payload, attack.Side, this.CharacterRootController.gameObject);
            if (!activated)
            {
                UnityEngine.Object.Destroy(hitbox.gameObject);
                return false;
            }

            attack.HasCommittedDelivery = true;

            return true;
        }

        internal void StartWindow()
        {
            var attack = _activeAttack;
            if (attack == null || !this.IsExecuting(attack) || attack.WindowStarted || _finishing) return;

            attack.WindowStarted = true;

            _isInAttackWindow = true;

            _didLastAttackWindowComplete = false;

            unchecked 
            {
                _attackSequence++; 
            }

            _attackStartedTime = Time.time;

            float duration = Mathf.Max(0f, attack.Skill.AttackAnimationClipHitboxSetProfile.AttackWindowDuration);
            float activation = attack.Skill.Style switch
            {
                SkillStyle.Ranged => duration,
                SkillStyle.Self => duration,

                _ => Mathf.Clamp(attack.Skill.AttackAnimationClipHitboxSetProfile.HitboxActivationDelay, 0f, duration)
            };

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

                switch (attack.Skill.Style)
                {
                    case SkillStyle.Melee:
                        this.CombatController.MeleeHitboxController?.DisableHitbox();
                        break;

                    case SkillStyle.Ranged:
                        this.FireRanged(attack);
                        break;

                    case SkillStyle.Self:                        
                        break;                  // No hitbox delivery. Common OnAttackEnd effects are applied below.

                    case SkillStyle.Area:
                        // Supports activation delay equal to window duration.
                        if (!attack.HasCommittedDelivery)
                        {
                            this.ActivateArea(attack);
                        }

                        break;
                }

                if (!this.IsExecuting(attack))
                {
                    this.ResolveInterruptedAttack(attack);
                    return;
                }

                if (attack.UsesIndependentHitboxDelivery && !attack.HasCommittedDelivery)
                {
                    this.ResolveInterruptedAttack(attack);
                    return;
                }

                this.CombatController.CombatResourcesHandler?.ResolveWindowEnded(attack);

                if (this.IsExecuting(attack))
                {
                    this.CombatController.CombatStatusEffectHandler?.ApplySkillStatusEffectsToSelf(attack.Skill, SkillStatusEffectTriggerType.OnAttackEnd);

                    _didLastAttackWindowComplete = this.IsExecuting(attack);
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
            if (attack.Skill.Style == SkillStyle.Melee)
            {
                this.CombatController.MeleeHitboxController?.DisableHitbox();
            }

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

            _didLastAttackWindowComplete = false;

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
                attack.HasCommittedDelivery = true;
            }
        }
    }
}
