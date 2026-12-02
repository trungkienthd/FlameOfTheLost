using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public class CharacterAITargetDetectionHandler : CharacterBehaviourControllerBase,
        ICharacterRefreshable,
        ICharacterDeathDisableable
    {
        // --- Configs ---
        [Header("Configs - Detection Synchronization")]
        [SerializeField, Min(0.05f)] private float _synchronizationInterval = 0.25f;
        public float SynchronizationInterval => _synchronizationInterval;

        // --- References ---
        //  1. Target Detection Triggers
        private CharacterAITargetDetectionTriggerController[] _detectionTriggers;

        // --- Runtime ---
        //  0. Death Disable State (Runtime)
        [Header("Runtime - Death Disable")]
        [SerializeField] private bool _isDeathDisabled;
        public bool IsDeathDisabled
        {
            get => _isDeathDisabled;
            private set => _isDeathDisabled = value;
        }

        //  1. Faction
        private CharacterFaction Faction => this.CharacterRootController.Faction;

        //  2. Detected Targets
        private readonly HashSet<CharacterRootController> _alertTargets = new();
        private readonly HashSet<CharacterRootController> _attackRangeTargets = new();
        private readonly HashSet<CharacterRootController> _fleeRangeTargets = new();

        //  3. Target Queries
        public bool HasAlertTarget          => this.CurrentAlertTarget != null;
        public bool HasAttackRangeTarget    => this.CurrentAttackRangeTarget != null;
        public bool HasFleeRangeTarget      => this.CurrentFleeRangeTarget != null;

        public CharacterRootController CurrentAlertTarget       => this.FindNearestTarget(CharacterAITargetDetectionRangeType.Alert);
        public CharacterRootController CurrentAttackRangeTarget => this.FindNearestTarget(CharacterAITargetDetectionRangeType.AttackRange);
        public CharacterRootController CurrentFleeRangeTarget   => this.FindNearestTarget(CharacterAITargetDetectionRangeType.FleeRange);

        public CharacterRootController CurrentTarget
        {
            get
            {
                if (this.IsDeathDisabled) return null;

                if (this.CurrentAttackRangeTarget   != null) return this.CurrentAttackRangeTarget;
                if (this.CurrentFleeRangeTarget     != null) return this.CurrentFleeRangeTarget;

                return this.CurrentAlertTarget;
            }
        }
        public Transform CurrentTargetTransform => this.CurrentTarget != null
            ? this.CurrentTarget.transform
            : null;

        //  4. Synchronization
        [Header("Runtime - Synchronization")]
        [SerializeField]
        private float _nextSynchronizationTime;

        // --- Unity Callbacks ---
        private void FixedUpdate()
        {
            if (this.IsDeathDisabled) return;

            if (Time.time < _nextSynchronizationTime) return;

            _nextSynchronizationTime = Time.time + this.SynchronizationInterval;

            this.ResynchronizePhysicalTargets();
        }

        // --- Public APIs ---
        //  0. Interface implementation
        //      0.1. ICharacterRefreshable implementation
        public int RefreshmentConfigurePriority => 85;
        public void RefreshCharacter(CharacterRefreshContext context)
        {
            this.IsDeathDisabled = false;

            this.ClearAllTargets();

            // Reacquire physical overlaps in a later physics update after Character Refresh.
            _nextSynchronizationTime = 0f;
        }

        //      0.2. ICharacterDeathDisableable implementation
        public int DeathDisablePriority => 5;
        public void DisableAfterCharacterDeath(CharacterDeathContext context)
        {
            this.IsDeathDisabled = true;

            this.ClearAllTargets();
        }

        //  1. Target Registration
        public void RegisterTarget(CharacterRootController target, CharacterAITargetDetectionRangeType rangeType)
        {
            if (this.IsDeathDisabled) return;

            // Registration represents physical presence. Do not reject a Character based on faction here.
            if (!this.IsPhysicalCandidate(target)) return;

            HashSet<CharacterRootController> targets = this.GetTargetSet(rangeType);

            targets?.Add(target);
        }
        public void UnregisterTarget(CharacterRootController target, CharacterAITargetDetectionRangeType rangeType)
        {
            if (target == null) return;

            HashSet<CharacterRootController> targets = this.GetTargetSet(rangeType);

            targets?.Remove(target);
        }
        public void ClearAllTargets()
        {
            _alertTargets.Clear();
            _attackRangeTargets.Clear();
            _fleeRangeTargets.Clear();
        }

        //  2. Query Registration
        public bool IsTargetDetected(CharacterRootController target)
        {
            if (!this.IsValidTarget(target)) return false;

            return _alertTargets.Contains(target) || _attackRangeTargets.Contains(target) || _fleeRangeTargets.Contains(target);
        }
        public bool IsTargetDetected(CharacterRootController target, CharacterAITargetDetectionRangeType rangeType)
        {
            if (!this.IsValidTarget(target)) return false;

            HashSet<CharacterRootController> targets = this.GetTargetSet(rangeType);

            return targets != null && targets.Contains(target);
        }
        public CharacterRootController FindNearestTarget(CharacterAITargetDetectionRangeType rangeType, Predicate<CharacterRootController> additionalFilter = null)
        {
            HashSet<CharacterRootController> targets = this.GetTargetSet(rangeType);

            return this.ResolveNearestValidTarget(targets, additionalFilter);
        }

        //  3. Physical Synchronization
        public void RequestPhysicalResynchronization()
        {
            _nextSynchronizationTime = 0f;
        }
        public void ResynchronizePhysicalTargets()
        {
            if (this.IsDeathDisabled) return;

            if (_detectionTriggers == null || _detectionTriggers.Length == 0) this.CacheDetectionTriggers();
            if (_detectionTriggers == null || _detectionTriggers.Length == 0) return;

            this.ClearAllTargets();

            for (int i = 0; i < _detectionTriggers.Length; i++)
            {
                CharacterAITargetDetectionTriggerController trigger = _detectionTriggers[i];

                if (trigger == null || !trigger.isActiveAndEnabled) continue;

                trigger.CollectOverlappingTargets(this);
            }
        }

        // --- Helpers ---
        //  1. Range Mapping
        private HashSet<CharacterRootController> GetTargetSet(CharacterAITargetDetectionRangeType rangeType)
        {
            return rangeType switch
            {
                CharacterAITargetDetectionRangeType.Alert       => _alertTargets,
                CharacterAITargetDetectionRangeType.AttackRange => _attackRangeTargets,
                CharacterAITargetDetectionRangeType.FleeRange   => _fleeRangeTargets,

                _ => null
            };
        }

        //  2. Validation
        private bool IsPhysicalCandidate(CharacterRootController target)
        {
            if (target == null) return false;
            if (this.CharacterRootController == null) return false;
            if (target == this.CharacterRootController) return false;

            return target.gameObject.activeInHierarchy;
        }
        private bool IsValidTarget(CharacterRootController target)
        {
            if (this.IsDeathDisabled) return false;

            if (!this.IsPhysicalCandidate(target)) return false;

            if (target.HPController != null && target.HPController.IsDead) return false;

            return CharacterAITargetValidationUtility.CanTarget(this.Faction, target.Faction);
        }

        //  3. Target Selection
        private CharacterRootController ResolveNearestValidTarget(HashSet<CharacterRootController> targets, Predicate<CharacterRootController> additionalFilter)
        {
            if (this.IsDeathDisabled || this.CharacterRootController == null || targets == null) return null;

            Vector2 selfPosition = this.CharacterRootController.transform.position;

            CharacterRootController nearestTarget = null;

            float nearestSqrDistance = float.MaxValue;

            foreach (CharacterRootController target in targets)
            {
                if (!this.IsValidTarget(target)) continue;
                
                if (additionalFilter != null && !additionalFilter(target)) continue;

                Vector2 direction = (Vector2)target.transform.position - selfPosition;

                float sqrDistance = direction.sqrMagnitude;

                if (sqrDistance >= nearestSqrDistance) continue;

                nearestSqrDistance = sqrDistance;
                nearestTarget = target;
            }

            return nearestTarget;
        }

        //  4. Trigger References
        private void CacheDetectionTriggers()
        {
            CharacterAITargetDetectionTriggerController[] candidates = this.GetComponentsInChildren<CharacterAITargetDetectionTriggerController>(true);

            List<CharacterAITargetDetectionTriggerController> validTriggers = new();

            foreach (CharacterAITargetDetectionTriggerController trigger in candidates)
            {
                if (trigger == null) continue;

                CharacterAITargetDetectionHandler owner = trigger.GetComponentInParent<CharacterAITargetDetectionHandler>(true);
                if (owner != this) continue;

                validTriggers.Add(trigger);
            }

            _detectionTriggers = validTriggers.ToArray();
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            this.CacheDetectionTriggers();
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (_detectionTriggers == null || _detectionTriggers.Length == 0)
            {
                Debug.LogWarning($"[{this.gameObject.name}.{nameof(CharacterAITargetDetectionHandler)}] No Target Detection triggers were discovered.", this);
            }
        }
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            this.IsDeathDisabled = false;

            this.ClearAllTargets();

            _nextSynchronizationTime = 0f;
        }
        protected override void CleanupStates()
        {
            this.ClearAllTargets();

            base.CleanupStates();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            _synchronizationInterval =
                Mathf.Max(0.05f, _synchronizationInterval);
        }
#endif
    }
}
