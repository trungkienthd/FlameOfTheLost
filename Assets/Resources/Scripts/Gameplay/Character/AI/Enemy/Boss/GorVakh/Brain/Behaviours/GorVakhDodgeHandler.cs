using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public sealed class GorVakhDodgeHandler : GorVakhBrainSubBehaviourBase
    {
        private sealed class AttackPrediction
        {
            public uint AttackSequence;
            public float PlannedDodgeTime;
            public bool Recognised;
            public bool Consumed;
        }

        // --- Runtime ---
        private readonly Dictionary<CharacterRootController, AttackPrediction> _predictions = new();

        private readonly HashSet<CharacterRootController> _detectedTargets = new();

        private readonly List<CharacterRootController> _observationCandidates = new();

        private readonly List<CharacterRootController> _expiredPredictions = new();

        [Header("Runtime")]
        [SerializeField] private float _nextDodgeTime;

        private CharacterAIAttackDodgeConfig DodgeAIConfig => this.Config?.AttackDodgeConfig;

        // --- Public APIs ---
        public bool TryReactToObservedAttacks()
        {
            CharacterAIAttackDodgeConfig config = this.DodgeAIConfig;

            if (config == null || this.DodgeController == null || this.TargetDetectionHandler == null) return false;

            if (this.GorVakhBrain.IsBrainActivityBlocked) return false;

            if (this.CombatController == null || this.CombatController.IsInAttackWindow) return false;

            if (this.DodgeController.DodgeState != CharacterDodgeState.None) return false;

            this.RemoveExpiredPredictions();

            if (!this.CanAttemptDodge())
            {
                this.CancelPendingPredictions();
                return false;
            }

            if (Time.time < _nextDodgeTime) return false;

            this.CollectObservationCandidates();

            CharacterRootController selectedAttacker = null;
            AttackPrediction selectedPrediction = null;

            float earliestActivation = float.PositiveInfinity;

            int observationCount = Mathf.Min(config.MaximumObservedTargets, _observationCandidates.Count);

            for (int i = 0; i < observationCount; i++)
            {
                CharacterRootController attacker = _observationCandidates[i];

                CharacterCombatController attackerCombat = attacker.CombatController;

                if (!this.IsThreateningAttack(attacker)) continue;

                AttackPrediction prediction = this.GetOrCreatePrediction(attacker);

                if (!prediction.Recognised || prediction.Consumed) continue;

                float activationTime = attackerCombat.AttackHitboxActivationTime;

                if (Time.time > activationTime + config.LateReactionTolerance)
                {
                    prediction.Consumed = true;
                    continue;
                }

                if (activationTime < earliestActivation)
                {
                    earliestActivation = activationTime;
                    selectedPrediction = prediction;
                    selectedAttacker = attacker;
                }
            }

            if (selectedAttacker == null || selectedPrediction == null) return false;

            // Hold position while waiting for the recognised attack's predicted dodge timing.
            if (Time.time < selectedPrediction.PlannedDodgeTime)
            {
                this.GorVakhBrain.StopMovement();

                this.GorVakhBrain.SetAIState(GorVakhAIState.Positioning);

                return true;
            }

            // Each prediction permits only one dodge attempt.
            selectedPrediction.Consumed = true;

            Vector2 direction = this.ChooseSafeDodgeDirection(selectedAttacker);

            if (direction.sqrMagnitude <= 0.0001f) return false;

            this.GorVakhBrain.StopMovement();

            if (this.EnemyInputHandler == null || !this.EnemyInputHandler.TryRequestDodge(direction)) return false;

            if (this.GorVakhBrain.IsBrainActivityBlocked) return true;

            _nextDodgeTime = Time.time + config.DodgeCooldown;

            this.GorVakhBrain.SetAIState(GorVakhAIState.Dodging);

            return true;
        }

        // --- Helpers ---
        //  1. Opponent Observation
        private void CollectObservationCandidates()
        {
            _detectedTargets.Clear();
            _observationCandidates.Clear();

            this.TargetDetectionHandler.CollectDetectedTargets(_detectedTargets);

            foreach (CharacterRootController target in _detectedTargets)
            {
                if (target == null || !target.IsAlive) continue;

                CharacterCombatController combat = target.CombatController;
                if (combat == null || !combat.HasObservableAttack || combat.ObservableAttackStyle != SkillStyle.Melee) continue;

                float distance = Vector2.Distance(this.GorVakhBrain.CurrentPosition, target.transform.position);
                if (distance > this.DodgeAIConfig.ObservationDistance) continue;

                _observationCandidates.Add(target);
            }

            // Observe the closest attacking opponents first.
            _observationCandidates.Sort
            (
                (left, right) =>
                {
                    float leftDistance  = ((Vector2)left.transform.position     - this.GorVakhBrain.CurrentPosition).sqrMagnitude;
                    float rightDistance = ((Vector2)right.transform.position    - this.GorVakhBrain.CurrentPosition).sqrMagnitude;

                    return leftDistance.CompareTo(rightDistance);
                }
            );
        }

        private bool IsThreateningAttack(CharacterRootController attacker)
        {
            if (attacker == null) return false;

            CharacterCombatController combat = attacker.CombatController;
            if (combat == null || !combat.HasObservableAttack || combat.ObservableAttackStyle != SkillStyle.Melee) return false;
            
            Vector2 directionToBoss = this.GorVakhBrain.CurrentPosition - (Vector2)attacker.transform.position;

            if (directionToBoss.magnitude > this.DodgeAIConfig.ThreatDistance) return false;

            if (directionToBoss.sqrMagnitude <= 0.0001f) return true;

            if (combat.CombatAimingHandler == null) return false;

            Vector2 attackDirection = combat.CombatAimingHandler.GetCurrentAttackDirection();
            if (attackDirection.sqrMagnitude <= 0.0001f) return false;

            float facingDot = Vector2.Dot(attackDirection.normalized, directionToBoss.normalized);

            return facingDot >= this.DodgeAIConfig.MinimumFacingDot;
        }

        //  2. Attack Prediction
        private AttackPrediction GetOrCreatePrediction(CharacterRootController attacker)
        {
            CharacterCombatController combat = attacker.CombatController;

            uint sequence = combat.AttackSequence;

            if (_predictions.TryGetValue(attacker, out AttackPrediction existing) && existing.AttackSequence == sequence)
            {
                return existing;
            }

            CharacterAIAttackDodgeConfig config = this.DodgeAIConfig;

            bool recognised = Random.value < config.RecognitionChance;

            float reactionDelay = Random.Range(config.MinimumReactionDelay, config.MaximumReactionDelay);
            float timingError = Random.Range(-config.MaximumTimingError, config.MaximumTimingError);
            float predictedDodgeTime = combat.AttackHitboxActivationTime - config.DesiredDodgeLeadTime + timingError;
            float plannedDodgeTime = Mathf.Max(Time.time + reactionDelay, predictedDodgeTime);

            float latestAcceptableDodgeTime = combat.AttackHitboxActivationTime + config.LateReactionTolerance;

            AttackPrediction prediction = new()
            {
                AttackSequence      = sequence,
                Recognised          = recognised,
                PlannedDodgeTime    = plannedDodgeTime,
                Consumed            = !recognised || plannedDodgeTime > latestAcceptableDodgeTime
            };

            _predictions[attacker] = prediction;

            return prediction;
        }

        private void RemoveExpiredPredictions()
        {
            _expiredPredictions.Clear();

            foreach (var pair in _predictions)
            {
                CharacterRootController attacker = pair.Key;

                if (attacker == null || !attacker.IsAlive || attacker.CombatController == null || !attacker.CombatController.HasObservableAttack || attacker.CombatController.AttackSequence != pair.Value.AttackSequence)
                {
                    _expiredPredictions.Add(attacker);
                }
            }

            foreach (CharacterRootController attacker in _expiredPredictions)
            {
                _predictions.Remove(attacker);
            }
        }

        //  3. Dodge Direction
        private Vector2 ChooseSafeDodgeDirection(CharacterRootController attacker)
        {
            Vector2 toAttacker = (Vector2)attacker.transform.position - this.GorVakhBrain.CurrentPosition;
            if (toAttacker.sqrMagnitude <= 0.0001f) return Vector2.zero;

            toAttacker.Normalize();

            // Prefer lateral evasions instead of backing away.
            Vector2 left = new(-toAttacker.y, toAttacker.x);
            Vector2 right = -left;

            if (Random.value < 0.5f)
            {
                (left, right) = (right, left);
            }

            if (this.IsDodgeDirectionSafe(left))
            {
                return left;
            }

            if (this.IsDodgeDirectionSafe(right))
            {
                return right;
            }

            return Vector2.zero;
        }

        private bool IsDodgeDirectionSafe(Vector2 direction)
        {
            if (this.DodgeController.DodgeConfig == null) return false;

            CharacterDodgeConfig dodgeConfig = this.DodgeController.DodgeConfig;

            float travelDistance = dodgeConfig.DodgeSpeed * dodgeConfig.DodgeDuration;

            RaycastHit2D obstacle = Physics2D.CircleCast(this.GorVakhBrain.CurrentPosition, this.DodgeAIConfig.SafetyRadius, direction.normalized, travelDistance, this.DodgeAIConfig.ObstacleLayers);

            return obstacle.collider == null;
        }

        //  4. Dodge-related Validation
        private bool CanAttemptDodge()
        {
            if (this.DodgeController == null) return false;

            if (this.DodgeController.DodgeConfig == null) return false;

            if (this.DodgeController.DodgeBlocked) return false;

            if (this.DodgeController.DodgeState != CharacterDodgeState.None) return false;

            if (this.EnemyInputHandler == null || this.EnemyInputHandler.IsHitSequenceInputBlocked) return false;

            if (this.ResourcesController == null) return false;

            return this.ResourcesController.CheckCost(this.DodgeController.DodgeConfig.DodgeCost).IsAccepted;
        }

        //  5. Runtime Reset
        public void CancelPendingPredictions()
        {
            // Keep the attack sequence identities to prevent rerolling recognition for the same attack.
            foreach (AttackPrediction prediction in _predictions.Values)
            {
                prediction.Consumed = true;
            }
        }

        public void ResetDodgeRuntime()
        {
            _predictions.Clear();
            _detectedTargets.Clear();
            _observationCandidates.Clear();
            _expiredPredictions.Clear();

            _nextDodgeTime = 0f;
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CleanupStates()
        {
            this.ResetDodgeRuntime();

            base.CleanupStates();
        }
    }
}