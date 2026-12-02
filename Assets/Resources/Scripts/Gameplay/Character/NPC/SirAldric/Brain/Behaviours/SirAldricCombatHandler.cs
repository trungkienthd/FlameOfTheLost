using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public class SirAldricCombatHandler : NPCBrainSubBehaviourBase
    {
        // --- Data / Configs ---
        [Header("Combat Config (Data)")]
        [SerializeField] private SirAldricCombatConfig _combatConfig;
        public SirAldricCombatConfig CombatConfig => _combatConfig;

        // --- References ---
        //  1. Target Detection
        [Header("References - Target Detection")]
        [SerializeField] private CharacterAITargetDetectionHandler _targetDetectionHandler;
        private CharacterAITargetDetectionHandler TargetDetectionHandler => _targetDetectionHandler;

        //  2. Brain
        private SirAldricBrainController AldricBrain => this.NPCBrainController as SirAldricBrainController;

        //  3. Character Components
        private CharacterCombatController           CombatController        => this.NPCRootController?.CombatController;
        private CharacterCombatLoadoutController    CombatLoadoutController => this.NPCRootController?.CombatLoadoutController;
        private HPController                        HPController            => this.NPCRootController?.HPController;
        private CharacterMovementHandler            MovementHandler         => this.NPCRootController?.MovementHandler;
        private CharacterDodgeController            DodgeController         => this.NPCRootController?.DodgeController;
        private InventoryController                 InventoryController     => this.NPCRootController?.InventoryController;
        private NPCInputHandler     NPCInputHandler => this.NPCRootController?.NPCInputHandler;
        private NPCDialogueHandler  Dialogue        => this.NPCRootController?.DialogueHandler;

        private CharacterAIAttackDodgeConfig AttackDodgeConfig => this.CombatConfig != null
            ? this.CombatConfig.AttackDodgeConfig
            : null;

        private Vector2 CurrentPosition => this.NPCRootController != null
            ? (Vector2)this.NPCRootController.transform.position
            : (Vector2)this.transform.position;

        // --- Runtime ---
        //  1. Engagement
        [Header("Runtime - Engagement")]
        [SerializeField] private CharacterRootController _engagedTarget;
        public CharacterRootController EngagedTarget => _engagedTarget;

        //  2. Combat Timers
        [Header("Runtime - Combat Timers")]
        [SerializeField] private float _nextDecisionTime;
        [SerializeField] private float _nextHeavyTime;
        [SerializeField] private float _nextGuardianTime;

        [SerializeField] private float _recoveryEndTime;
        [SerializeField] private float _pendingRecoveryDuration;

        //  3. Attack
        [Header("Runtime - Attack")]
        [SerializeField] private bool _attackWindowObserved;
        [SerializeField] private float _attackStartedTime;

        //  4. Attack Observation
        [Header("Runtime - Attack Observation")]
        [SerializeField] private CharacterRootController _observedAttacker;
        [SerializeField] private uint _observedAttackSequence;
        [SerializeField] private bool _hasObservedAttack;
        [SerializeField] private bool _hasPendingDodge;
        [SerializeField] private float _plannedDodgeTime;
        [SerializeField] private float _nextIntelligentDodgeTime;

        // --- Constants ---
        private const float AttackStartGraceDuration = 0.1f;

        // --- Public APIs ---
        //  1. Combat Update
        public void TickCombat()
        {
            if (!this.EnsureBound()) return;

            if (this.AldricBrain == null) return;
            if (this.CombatConfig == null) return;
            if (this.AldricBrain.IsDeathDisabled) return;

            SirAldricAIState state = this.AldricBrain.CurrentAIState;

            if (!this.IsCombatEligibleState(state))
            {
                this.SetEngagedTarget(null);
                return;
            }

            if (this.Dialogue != null && this.Dialogue.IsConversationActive) return;

            // Dodge and Dodge Recovery override ordinary AI movement and attack decisions.
            if (this.DodgeController != null && this.DodgeController.DodgeState != CharacterDodgeState.None)
            {
                this.StopMovement();
                return;
            }

            if (state == SirAldricAIState.Retreating)
            {
                this.FinishDodgeState();
                return;
            }

            // Attack lifecycle must finish before another decision.
            if (state == SirAldricAIState.NormalAttacking || state == SirAldricAIState.SpecialAttacking)
            {
                this.HandleAttackingState();
                return;
            }

            if (state == SirAldricAIState.Recovering)
            {
                this.HandleRecoveringState();
                return;
            }

            if (this.NPCInputHandler == null || this.NPCInputHandler.IsDeathDisabled)
            {
                this.StopMovement();
                return;
            }

            if (this.NPCInputHandler.IsHitSequenceInputBlocked)
            {
                this.StopMovement();
                return;
            }

            // Existing target remains valid only while eligible.
            if (!this.IsValidEngagementTarget(this.EngagedTarget))
            {
                this.SetEngagedTarget(null);
            }

            if (this.EngagedTarget == null)
            {
                this.SetEngagedTarget(this.FindEngagementTarget());
            }

            if (this.EngagedTarget == null)
            {
                this.EndEngagement();
                return;
            }

            if (state == SirAldricAIState.Following || state == SirAldricAIState.Regrouping || state == SirAldricAIState.HostileAlert || state == SirAldricAIState.Alert)
            {
                this.AldricBrain.SetAIState(SirAldricAIState.Chasing);
            }

            // Attack observation must not be limited by the normal combat decision interval.
            if (this.TryIntelligentDodge()) return;

            if (_hasPendingDodge)
            {
                this.StopMovement();
                this.FaceEngagedTarget();
                return;
            }

            // Ordinary offensive decisions are rate-limited.
            if (Time.time < _nextDecisionTime)
            {
                this.HandlePositioning();
                return;
            }

            _nextDecisionTime = Time.time + this.CombatConfig.DecisionInterval;

            if (this.TryGuardianResolve()) return;
            if (this.TryOathboundStrike()) return;
            if (this.TryNormalAttack()) return;

            this.HandlePositioning();
        }

        //  2. Runtime Reset
        public void ResetCombatRuntime()
        {
            _engagedTarget = null;

            _nextDecisionTime = 0f;
            _nextHeavyTime = 0f;
            _nextGuardianTime = 0f;

            _recoveryEndTime = 0f;
            _pendingRecoveryDuration = 0f;

            _attackWindowObserved = false;
            _attackStartedTime = 0f;

            this.ClearAttackObservation();

            _nextIntelligentDodgeTime = 0f;
        }

        //  3. Combat Cancellation
        public void CancelCombat()
        {
            this.ResetCombatRuntime();
            this.StopMovement();
        }

        // --- Helpers ---
        //  1. Eligibility
        private bool IsCombatEligibleState(SirAldricAIState state)
        {
            if (this.AldricBrain == null) return false;
            if (!this.AldricBrain.IsAllied && !this.AldricBrain.IsHostile) return false;
            if (this.AldricBrain.IsAllied && this.AldricBrain.StoryPhase != SirAldricStoryPhase.Released) return false;

            switch (state)
            {
                case SirAldricAIState.Following:
                case SirAldricAIState.Regrouping:
                case SirAldricAIState.Alert:
                case SirAldricAIState.Chasing:
                case SirAldricAIState.Positioning:
                case SirAldricAIState.NormalAttacking:
                case SirAldricAIState.SpecialAttacking:
                case SirAldricAIState.Recovering:
                case SirAldricAIState.Retreating:
                    return true;

                case SirAldricAIState.HostileAlert:
                    return this.AldricBrain.IsHostile;

                default:
                    return false;
            }
        }

        //  2. Engagement
        private void SetEngagedTarget(CharacterRootController target)
        {
            if (_engagedTarget == target) return;

            this.CancelPendingDodge();

            _engagedTarget = target;
        }
        private CharacterRootController FindEngagementTarget()
        {
            CharacterAITargetDetectionHandler detector = this.TargetDetectionHandler;

            if (detector == null || detector.IsDeathDisabled) return null;

            CharacterRootController target = detector.FindNearestTarget(CharacterAITargetDetectionRangeType.AttackRange, this.IsValidEngagementTarget);

            if (target != null)
                return target;

            return detector.FindNearestTarget(CharacterAITargetDetectionRangeType.Alert, this.IsValidEngagementTarget);
        }
        private bool IsValidEngagementTarget(CharacterRootController target)
        {
            if (target == null || this.NPCRootController == null || this.CombatConfig == null) return false;
            if (target == this.NPCRootController) return false;
            if (!target.gameObject.activeInHierarchy) return false;
            if (target.HPController != null && target.HPController.IsDead) return false;

            CharacterAITargetDetectionHandler detector = this.TargetDetectionHandler;
            if (detector == null || !detector.IsTargetDetected(target)) return false;

            if (!CharacterAITargetValidationUtility.CanTarget(this.NPCRootController.Faction, target.Faction)) return false;

            if (this.AldricBrain.IsAllied)
            {
                PlayerRootController player = this.AldricBrain.Player;
                if (player == null || !player.gameObject.activeInHierarchy) return false;
                if (player.HPController != null && player.HPController.IsDead) return false;

                float targetToPlayer = Vector2.Distance(target.transform.position, player.transform.position);
                float aldricToPlayer = Vector2.Distance(this.CurrentPosition, player.transform.position);
                float maximumDistance = this.CombatConfig.MaximumDistanceFromPlayer;

                return targetToPlayer <= maximumDistance && aldricToPlayer <= maximumDistance;
            }

            if (this.AldricBrain.IsHostile)
            {
                // Betrayed Aldric's story target is the Player.
                return target.Faction == CharacterFaction.Player;
            }

            return false;
        }
        private void EndEngagement()
        {
            this.SetEngagedTarget(null);

            if (this.AldricBrain == null) return;

            SirAldricAIState state = this.AldricBrain.CurrentAIState;

            if (this.AldricBrain.IsAllied)
            {
                if (state == SirAldricAIState.Following || state == SirAldricAIState.Regrouping) return;

                this.AldricBrain.SetAIState(this.AldricBrain.Player != null ? SirAldricAIState.Following : SirAldricAIState.WaitingForPlayer);

                return;
            }

            if (this.AldricBrain.IsHostile && state != SirAldricAIState.HostileAlert)
            {
                this.AldricBrain.SetAIState(SirAldricAIState.HostileAlert);
            }
        }

        //  3. Positioning
        private void HandlePositioning()
        {
            if (this.EngagedTarget == null) return;

            Vector2 toTarget = (Vector2)this.EngagedTarget.transform.position - this.CurrentPosition;

            this.FaceDirection(toTarget);

            if (toTarget.magnitude <= this.CombatConfig.PreferredCombatDistance)
            {
                this.StopMovement();

                this.AldricBrain.SetAIState(SirAldricAIState.Positioning);

                return;
            }

            this.AldricBrain.SetAIState(SirAldricAIState.Chasing);

            this.Move(toTarget, this.CombatConfig.ChaseSpeedMultiplier);
        }
        private void Move(Vector2 direction, float speedMultiplier)
        {
            if (direction.sqrMagnitude <= 0.0001f || this.NPCInputHandler == null || this.MovementHandler == null || !this.NPCInputHandler.AllowAIInput)
            {
                this.StopMovement();
                return;
            }

            this.MovementHandler?.SetAIMovementSpeedMultiplier(speedMultiplier);

            this.NPCInputHandler?.SetMoveInput(direction.normalized);
        }
        private void StopMovement()
        {
            this.NPCInputHandler?.ClearMoveInput();

            this.MovementHandler?.SetAIMovementSpeedMultiplier(1f);
        }
        private void FaceDirection(Vector2 direction)
        {
            if (direction.sqrMagnitude <= 0.0001f) return;

            this.NPCRootController?.VisualController?.ForceFacing(direction);
        }
        private void FaceEngagedTarget()
        {
            if (this.EngagedTarget == null) return;

            Vector2 direction = (Vector2)this.EngagedTarget.transform.position - this.CurrentPosition;
            this.FaceDirection(direction);
        }

        //   4. Normal Attack
        private bool TryNormalAttack()
        {
            if (!this.IsTargetWithinRange(this.CombatConfig.NormalAttackRange)) return false;

            if (this.CombatController == null || this.CombatLoadoutController == null) return false;
            if (this.CombatController.IsInAttackWindow || this.CombatController.IsAttackLocked) return false;

            RuntimeWeapon weapon = this.CombatLoadoutController.ActiveEquippedRuntimeWeapon;
            if (weapon == null || weapon.NormalSkill == null) return false;

            this.StopMovement();
            this.FaceEngagedTarget();

            if (!this.CombatController.TryDoNormalAttack(this.CombatConfig.AttackSide)) return false;

            this.BeginAttack(SirAldricAIState.NormalAttacking, this.CombatConfig.NormalRecoveryDuration);

            return true;
        }

        //   5. Oathbound Strike
        private bool TryOathboundStrike()
        {
            SkillProfile skill = this.CombatConfig.OathboundStrike;

            if (skill == null) return false;
            if (Time.time < _nextHeavyTime) return false;

            if (!this.IsTargetWithinRange(this.CombatConfig.HeavyAttackRange)) return false;

            if (Random.value > this.CombatConfig.HeavyAttackChance) return false;

            if (!this.TrySpecialAttack(skill)) return false;

            _nextHeavyTime = Time.time + this.CombatConfig.HeavyReuseDelay;

            return true;
        }

        //   6. Guardian's Resolve
        private bool TryGuardianResolve()
        {
            SkillProfile skill = this.CombatConfig.GuardiansResolve;

            if (skill == null) return false;
            if (Time.time < _nextGuardianTime) return false;

            if (!this.IsTargetWithinRange(this.CombatConfig.GuardianRange)) return false;

            bool isSurrounded = this.CountNearbyHostiles(this.CombatConfig.GuardianRange) >= this.CombatConfig.GuardianEnemyCount;

            bool isVulnerable = this.GetHealthRatio() <= this.CombatConfig.GuardianHealthThreshold;

            bool protectingPlayer = false;

            if (this.AldricBrain.IsAllied && this.AldricBrain.Player != null && this.EngagedTarget != null)
            {
                float targetToPlayer = Vector2.Distance(this.EngagedTarget.transform.position, this.AldricBrain.Player.transform.position);
                protectingPlayer = targetToPlayer <= this.CombatConfig.PlayerProtectionRadius;
            }

            if (!isSurrounded && !isVulnerable && !protectingPlayer) return false;

            if (!this.TrySpecialAttack(skill)) return false;

            _nextGuardianTime = Time.time + this.CombatConfig.GuardianReuseDelay;

            return true;
        }

        //   7. Special Skill Execution
        private bool TrySpecialAttack(SkillProfile skill)
        {
            if (skill == null || this.CombatController == null || this.CombatLoadoutController == null) return false;

            if (this.CombatController.IsInAttackWindow || this.CombatController.IsSpecialAttackLocked) return false;

            RuntimeWeapon weapon = this.CombatLoadoutController.ActiveEquippedRuntimeWeapon;
            if (weapon == null || weapon.Profile == null) return false;

            // Character-learned skills must exist in Inventory.
            if (skill.DefaultProvisionType == SkillProvisionType.CharacterLearned)
            {
                if (this.InventoryController == null || !this.InventoryController.HasLearnedSpecialSkill(skill)) return false;
            }

            // Do not bypass the loadout validation rules.
            if (weapon.ActiveSpecialSkill != skill)
            {
                if (!this.CombatLoadoutController.TrySetActiveEquippedWeaponActiveSpecialSkill(skill)) return false;
            }

            this.StopMovement();
            this.FaceEngagedTarget();

            if (!this.CombatController.TryDoSpecialAttack(this.CombatConfig.AttackSide)) return false;

            this.BeginAttack(SirAldricAIState.SpecialAttacking, this.CombatConfig.SpecialRecoveryDuration);

            return true;
        }

        //   8. Attack Lifecycle
        private void BeginAttack(SirAldricAIState state, float recoveryDuration)
        {
            _pendingRecoveryDuration = recoveryDuration;
            _recoveryEndTime = 0f;

            _attackWindowObserved = this.CombatController != null && this.CombatController.IsInAttackWindow;
            _attackStartedTime = Time.time;

            // Aldric cannot retain a pending dodge after committing to his own attack.
            this.CancelPendingDodge();

            this.AldricBrain.SetAIState(state);
        }
        private void HandleAttackingState()
        {
            this.StopMovement();

            if (this.CombatController != null && this.CombatController.IsInAttackWindow)
            {
                _attackWindowObserved = true;
                return;
            }

            // Allow the Combat Controller to begin its coroutine.
            if (!_attackWindowObserved && Time.time - _attackStartedTime < SirAldricCombatHandler.AttackStartGraceDuration) return;

            _recoveryEndTime = Time.time + _pendingRecoveryDuration;

            this.AldricBrain.SetAIState(SirAldricAIState.Recovering);
        }
        private void HandleRecoveringState()
        {
            this.StopMovement();

            if (Time.time < _recoveryEndTime) return;

            if (!this.IsValidEngagementTarget(this.EngagedTarget))
            {
                this.EndEngagement();
                return;
            }

            this.AldricBrain.SetAIState(SirAldricAIState.Chasing);
        }

        //  9. Intelligent Dodge
        private bool TryIntelligentDodge()
        {
            CharacterAIAttackDodgeConfig config = this.AttackDodgeConfig;

            if (config == null) return false;
            if (this.EngagedTarget == null) return false;
            if (this.DodgeController == null) return false;

            // One observed attacker for Sir Aldric.
            CharacterRootController attacker = this.EngagedTarget;

            CharacterCombatController attackerCombat = attacker.CombatController;

            if (attackerCombat == null || !attackerCombat.HasObservableAttack || attackerCombat.ObservableAttackStyle != SkillStyle.Melee)
            {
                this.CancelPendingDodge();
                return false;
            }

            // Cannot dodge during own attack or Dodge recovery.
            if (this.CombatController != null && this.CombatController.IsInAttackWindow) return false;

            if (this.DodgeController.DodgeState != CharacterDodgeState.None) return false;

            if (Time.time < _nextIntelligentDodgeTime) return false;

            float distance = Vector2.Distance(this.CurrentPosition, attacker.transform.position);
            if (distance > config.ObservationDistance)
            {
                this.CancelPendingDodge();
                return false;
            }
            if (distance > config.ThreatDistance)
            {
                this.CancelPendingDodge();
                return false;
            }

            if (!this.IsAttackerFacingAldric(attacker, config.MinimumFacingDot))
            {
                this.CancelPendingDodge();
                return false;
            }

            uint sequence = attackerCombat.AttackSequence;

            // Observe each attack sequence only once.
            if (!_hasObservedAttack || _observedAttacker != attacker || _observedAttackSequence != sequence)
            {
                _observedAttacker = attacker;
                _observedAttackSequence = sequence;
                _hasObservedAttack = true;
                _hasPendingDodge = false;

                // A failed recognition roll is final for this attack.
                if (Random.value > config.RecognitionChance) return false;

                float reactionDelay = Random.Range(config.MinimumReactionDelay, config.MaximumReactionDelay);

                float timingError = Random.Range(-config.MaximumTimingError, config.MaximumTimingError);

                float predictedDodgeTime = attackerCombat.AttackHitboxActivationTime - config.DesiredDodgeLeadTime + timingError;

                // Aldric cannot react before recognition completes.
                _plannedDodgeTime = Mathf.Max(Time.time + reactionDelay, predictedDodgeTime);

                _hasPendingDodge = true;
            }

            if (!_hasPendingDodge) return false;

            if (Time.time < _plannedDodgeTime) return false;

            // If the predicted opportunity has already passed, Aldric misses this dodge rather than reacting forever.
            _hasPendingDodge = false;

            if (Time.time > attackerCombat.AttackHitboxActivationTime + config.LateReactionTolerance) return false;

            Vector2 direction = this.ChooseSafeDodgeDirection(attacker.transform.position);
            if (direction.sqrMagnitude <= 0.0001f) return false;

            this.StopMovement();

            if (!this.DodgeController.TryDodge(direction)) return false;

            _nextIntelligentDodgeTime = Time.time + config.DodgeCooldown;

            this.AldricBrain.SetAIState(SirAldricAIState.Retreating);

            return true;
        }
        private void CancelPendingDodge()
        {
            _hasPendingDodge = false;
            _plannedDodgeTime = 0f;
        }
        private void ClearAttackObservation()
        {
            this.CancelPendingDodge();

            _observedAttacker = null;
            _observedAttackSequence = 0;
            _hasObservedAttack = false;
        }

        //  10. Attack Direction
        private bool IsAttackerFacingAldric(CharacterRootController attacker, float minimumDot)
        {
            if (attacker == null) return false;

            CharacterVisualController visual = attacker.VisualController;
            if (visual == null) return false;

            Vector2 forward = visual.FacingStatus switch
            {
                CharacterFacingStatus.Up => Vector2.up,
                CharacterFacingStatus.Down => Vector2.down,
                CharacterFacingStatus.Side => visual.IsFacingRight ? Vector2.right : Vector2.left,
                _ => Vector2.zero
            };

            if (forward.sqrMagnitude <= 0.0001f) return false;

            Vector2 toAldric = this.CurrentPosition - (Vector2)attacker.transform.position;
            if (toAldric.sqrMagnitude <= 0.0001f) return true;

            float dot = Vector2.Dot(forward.normalized, toAldric.normalized);

            return dot >= minimumDot;
        }

        //  11. Dodge Direction Selection
        private Vector2 ChooseSafeDodgeDirection(Vector2 attackerPosition)
        {
            Vector2 away = this.CurrentPosition - attackerPosition;
            if (away.sqrMagnitude <= 0.0001f) return Vector2.zero;

            away.Normalize();

            Vector2 sideways = new Vector2(-away.y, away.x);

            if (this.IsDodgeDirectionSafe(away)) return away;

            // Randomize which side is attempted first.
            if (Random.value < 0.5f) sideways = -sideways;

            if (this.IsDodgeDirectionSafe(sideways)) return sideways;

            if (this.IsDodgeDirectionSafe(-sideways)) return -sideways;

            return Vector2.zero;
        }
        private bool IsDodgeDirectionSafe(Vector2 direction)
        {
            CharacterAIAttackDodgeConfig config = this.AttackDodgeConfig;
            if (config == null || this.DodgeController == null || this.DodgeController.DodgeConfig == null) return false;

            if (config.ObstacleLayers.value == 0 || direction.sqrMagnitude <= 0.0001f) return false;
            
            float travelDistance = this.DodgeController.DodgeConfig.DodgeSpeed * this.DodgeController.DodgeConfig.DodgeDuration;

            Vector2 destination = this.CurrentPosition + direction.normalized * travelDistance;

            // Do not dodge beyond the companion boundary.
            if (this.AldricBrain.IsAllied && this.AldricBrain.Player != null)
            {
                float distanceToPlayer = Vector2.Distance(destination, this.AldricBrain.Player.transform.position);

                if (distanceToPlayer > this.CombatConfig.MaximumDistanceFromPlayer) return false;
            }

            RaycastHit2D obstacle = Physics2D.CircleCast(this.CurrentPosition, config.SafetyRadius, direction.normalized, travelDistance, config.ObstacleLayers);

            return obstacle.collider == null;
        }
        private void FinishDodgeState()
        {
            this.StopMovement();

            if (this.DodgeController != null && this.DodgeController.DodgeState != CharacterDodgeState.None) return;

            if (!this.IsValidEngagementTarget(this.EngagedTarget))
            {
                this.EndEngagement();
                return;
            }

            this.AldricBrain.SetAIState(SirAldricAIState.Chasing);
        }

        //   12. Range / Health / Threat Helpers
        private bool IsTargetWithinRange(float range)
        {
            if (this.EngagedTarget == null) return false;

            float distance = Vector2.Distance(this.CurrentPosition, this.EngagedTarget.transform.position);

            return distance <= range;
        }
        private float GetHealthRatio()
        {
            HPController hp = this.HPController;

            if (hp == null || hp.MaxValue <= 0) return 1f;

            return Mathf.Clamp01((float)hp.CurrentValue / hp.MaxValue);
        }
        private int CountNearbyHostiles(float radius)
        {
            if (this.CombatConfig == null || this.NPCRootController == null) return 0;

            Collider2D[] hits = Physics2D.OverlapCircleAll(this.CurrentPosition, radius, this.CombatConfig.TargetLayers);

            HashSet<int> characterIds = new();

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit == null) continue;

                CharacterRootController character = hit.GetComponentInParent<CharacterRootController>();
                if (!this.IsNearbyHostile(character)) continue;

                characterIds.Add(character.GetInstanceID());
            }

            return characterIds.Count;
        }
        private bool IsNearbyHostile(CharacterRootController target)
        {
            if (target == null || this.NPCRootController == null || target == this.NPCRootController) return false;
            if (!target.gameObject.activeInHierarchy) return false;
            if (target.HPController != null && target.HPController.IsDead) return false;

            return CharacterAITargetValidationUtility.CanTarget(this.NPCRootController.Faction, target.Faction);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.TargetDetectionHandler == null)
            {
                NPCRootController root = this.NPCRootController;
                if (root == null) root = this.GetComponentInParent<NPCRootController>();
                if (root != null) _targetDetectionHandler = root.GetComponentInChildren<CharacterAITargetDetectionHandler>(true);
            }
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.CombatConfig == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(SirAldricCombatHandler)}] {nameof(SirAldricCombatConfig)} is missing.", this);
            }

            if (this.TargetDetectionHandler == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(SirAldricCombatHandler)}] {nameof(CharacterAITargetDetectionHandler)} is missing.", this);
            }
        }
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            this.ResetCombatRuntime();
        }
        protected override void CleanupStates()
        {
            this.CancelCombat();

            base.CleanupStates();
        }
    }
}
