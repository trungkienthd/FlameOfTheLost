using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterTargetDetectionCompositionHandler))]
    [RequireComponent(typeof(CharacterTargetDetectionQueryHandler))]
    [RequireComponent(typeof(CharacterTargetDetectionSynchronizationHandler))]
    public class CharacterTargetDetectionHandler : CharacterConfiguredBehaviourBase<CharacterTargetDetectionConfig>,
          ICharacterRefreshable,
          ICharacterDeathDisableable
    {
        // --- References ---
        //  1. Sub-Behaviours
        [Header("References - Sub-Behaviours")]
        [SerializeField] private CharacterTargetDetectionCompositionHandler     _compositionHandler;
        [SerializeField] private CharacterTargetDetectionQueryHandler           _queryHandler;
        [SerializeField] private CharacterTargetDetectionSynchronizationHandler _synchronizationHandler;
        private CharacterTargetDetectionCompositionHandler      CompositionHandler      => _compositionHandler;
        private CharacterTargetDetectionQueryHandler            QueryHandler            => _queryHandler;
        private CharacterTargetDetectionSynchronizationHandler  SynchronizationHandler  => _synchronizationHandler;

        //  2. Detection Sources
        [Header("Runtime - Detection Sources")]
        [SerializeField] private List<CharacterTargetDetectionSourceSubBehaviourBase> _detectionSources = new();
        internal IReadOnlyList<CharacterTargetDetectionSourceSubBehaviourBase> DetectionSources => _detectionSources;
        internal int DetectionSourceCount => _detectionSources.Count;

        // --- Configs ---
        public float SynchronizationInterval => this.Config != null
            ? this.Config.SynchronizationInterval
            : 0.05f;

        // --- Runtime ---
        //  1. Death Disable State
        [Header("Runtime - Death Disable")]
        [SerializeField] private bool _isDeathDisabled;
        public bool IsDeathDisabled
        {
            get => _isDeathDisabled;
            private set => _isDeathDisabled = value;
        }

        //  2. Composition State
        [Header("Runtime - Composition")]
        [SerializeField] private bool _isCompositionReady;
        public bool IsCompositionReady => _isCompositionReady;
        private bool _isReconciling;

        //  3. Detection State
        private readonly Dictionary<CharacterTargetDetectionSourceSubBehaviourBase, HashSet<CharacterRootController>> _detectedCharactersBySource = new();
        internal IReadOnlyDictionary<CharacterTargetDetectionSourceSubBehaviourBase, HashSet<CharacterRootController>> DetectedCharactersBySource => _detectedCharactersBySource;

        internal bool CanDetect => this.IsCompositionReady && !this.IsDeathDisabled && this.isActiveAndEnabled && this.CharacterRootController != null && this.Config != null;

        //  4. Target Queries
        public bool HasAlertTarget          => this.CurrentAlertTarget          != null;
        public bool HasAttackRangeTarget    => this.CurrentAttackRangeTarget    != null;
        public bool HasFleeRangeTarget      => this.CurrentFleeRangeTarget      != null;

        public CharacterRootController CurrentAlertTarget       => this.FindNearestTarget(CharacterTargetDetectionRangeType.AlertRange);
        public CharacterRootController CurrentAttackRangeTarget => this.FindNearestTarget(CharacterTargetDetectionRangeType.AttackRange);
        public CharacterRootController CurrentFleeRangeTarget   => this.FindNearestTarget(CharacterTargetDetectionRangeType.FleeRange);

        public CharacterRootController CurrentTarget
        {
            get
            {
                if (!this.CanDetect) return null;

                CharacterRootController target = this.CurrentAttackRangeTarget;
                if (target != null) return target;

                target = this.CurrentFleeRangeTarget;
                if (target != null) return target;

                return this.CurrentAlertTarget;
            }
        }

        public Transform CurrentTargetTransform
        {
            get
            {
                CharacterRootController target = this.CurrentTarget;

                return target != null
                    ? target.transform
                    : null;
            }
        }

        // --- Unity Callbacks ---
        private void OnEnable()
        {
            this.ClearAllTargets();

            this.RequestPhysicalResynchronization();
        }
        private void OnDisable()
        {
            this.ClearAllTargets();
        }
        private void FixedUpdate()
        {
            if (this.SynchronizationHandler == null) return;

            this.SynchronizationHandler.Tick();
        }

        // --- Public APIs ---
        //  0. Interface Implementations
        //      0.1. ICharacterRefreshable
        public int RefreshmentConfigurePriority => 85;
        public void RefreshCharacter(CharacterRefreshContext context)
        {
            this.IsDeathDisabled = false;

            this.ReconcileDetectionSources();
        }

        //      0.2. ICharacterDeathDisableable
        public int DeathDisablePriority => 5;
        public void DisableAfterCharacterDeath(CharacterDeathContext context)
        {
            this.IsDeathDisabled = true;

            this.ClearAllTargets();
        }

        //  1. Trigger Configuration Queries
        public bool TryGetTriggerConfig(CharacterTargetDetectionRangeType rangeType, out CharacterTargetDetectionTriggerConfig config)
        {
            config = null;

            if (this.Config == null) return false;

            return this.Config.TryGetTriggerConfig(rangeType, out config);
        }

        public CharacterTargetDetectionTriggerConfig GetTriggerConfig(CharacterTargetDetectionRangeType rangeType)
        {
            return this.TryGetTriggerConfig(rangeType, out var config)
                ? config
                : null;
        }

        public bool HasTriggerConfig(CharacterTargetDetectionRangeType rangeType)
        {
            return this.TryGetTriggerConfig(rangeType, out _);
        }

        //  2. Physical Character Queries
        public bool IsCharacterDetected(CharacterRootController character)
        {
            return this.QueryHandler != null && this.QueryHandler.ContainsDetectedCharacter(character, null, false);
        }
        public bool IsCharacterDetected(CharacterRootController character, CharacterTargetDetectionRangeType rangeType)
        {
            return this.QueryHandler != null && this.QueryHandler.ContainsDetectedCharacter(character, rangeType, false);
        }
        public CharacterRootController FindNearestCharacter(CharacterTargetDetectionRangeType rangeType, Predicate<CharacterRootController> additionalFilter = null)
        {
            return this.QueryHandler != null
                ? this.QueryHandler.ResolveNearestCharacter(rangeType, false, additionalFilter)
                : null;
        }
        public CharacterRootController FindNearestCharacter(Predicate<CharacterRootController> additionalFilter = null)
        {
            return this.QueryHandler != null
                ? this.QueryHandler.ResolveNearestCharacter(null, false, additionalFilter)
                : null;
        }

        //  3. Valid Target Queries
        public bool IsTargetDetected(CharacterRootController target)
        {
            return this.QueryHandler != null && this.QueryHandler.ContainsDetectedCharacter(target, null, true);
        }
        public bool IsTargetDetected(CharacterRootController target, CharacterTargetDetectionRangeType rangeType)
        {
            return this.QueryHandler != null && this.QueryHandler.ContainsDetectedCharacter(target, rangeType, true);
        }
        public bool HasTarget(CharacterTargetDetectionRangeType rangeType)
        {
            return this.FindNearestTarget(rangeType) != null;
        }
        public CharacterRootController FindNearestTarget(CharacterTargetDetectionRangeType rangeType, Predicate<CharacterRootController> additionalFilter = null)
        {
            return this.QueryHandler != null
                ? this.QueryHandler.ResolveNearestCharacter(rangeType, true, additionalFilter)
                : null;
        }
        public CharacterRootController FindNearestTarget(Predicate<CharacterRootController> additionalFilter = null)
        {
            return this.QueryHandler != null
                ? this.QueryHandler.ResolveNearestCharacter(null, true, additionalFilter)
                : null;
        }

        //  4. Multiple Character Queries
        public int CollectDetectedCharacters(HashSet<CharacterRootController> results, Predicate<CharacterRootController> additionalFilter = null)
        {
            return this.CollectDetectedCharactersInternal(null, results, false, additionalFilter);
        }
        public int CollectDetectedCharacters(CharacterTargetDetectionRangeType rangeType, HashSet<CharacterRootController> results, Predicate<CharacterRootController> additionalFilter = null)
        {
            return this.CollectDetectedCharactersInternal(rangeType, results, false, additionalFilter);
        }
        public int CollectDetectedTargets(HashSet<CharacterRootController> results, Predicate<CharacterRootController> additionalFilter = null)
        {
            return this.CollectDetectedCharactersInternal(null, results, true, additionalFilter);
        }
        public int CollectDetectedTargets(CharacterTargetDetectionRangeType rangeType, HashSet<CharacterRootController> results, Predicate<CharacterRootController> additionalFilter = null)
        {
            return this.CollectDetectedCharactersInternal(rangeType, results, true, additionalFilter);
        }

        //  5. Physical Synchronization
        public void RequestPhysicalResynchronization()
        {
            if (this.SynchronizationHandler == null) return;

            this.SynchronizationHandler.RequestPhysicalResynchronization();
        }
        public void ResynchronizePhysicalTargets()
        {
            if (this.SynchronizationHandler == null) return;

            this.SynchronizationHandler.ResynchronizePhysicalTargets();
        }

        public void ClearAllTargets()
        {
            foreach (var entry in _detectedCharactersBySource)
            {
                entry.Value.Clear();
            }
        }

        //  6. Detection Source Composition
        public void ApplyDetectionConfig(CharacterTargetDetectionConfig config)
        {
            if (_isReconciling)
            {
                Debug.LogError($"[{this.CharacterName}.{this.GetType().Name}] Cannot change Target Detection Config while detection sources are being reconciled.", this);
                return;
            }

            // Avoid unnecessary immediate reconciliation when the same configuration has already been applied.
            if (this.Config == config && this.IsCompositionReady) return;

            // Replace the previous configuration rather than caching only when null.
            this.SetConfig(config);

            // If called before Awake/binding, initialization will construct the detection sources later.
            if (!this.AreSupportingSubBehavioursBound())
            {
                _isCompositionReady = false;

                this.ClearAllTargets();

                return;
            }

            // The Handler is already initialized. Reconcile the hierarchy immediately.
            this.ReconcileDetectionSources();
        }

        //  7. Detection Source Composition
        public void ReconcileDetectionSources()
        {
            if (_isReconciling) return;

            _isCompositionReady = false;

            this.ClearAllTargets();

            if (!this.AreSupportingSubBehavioursBound()) return;

            _isReconciling = true;

            try
            {
                _isCompositionReady = this.CompositionHandler.ReconcileDetectionSources();
            }
            finally
            {
                _isReconciling = false;
            }

            this.RequestPhysicalResynchronization();
        }

        // --- Internal APIs ---
        //  1. Detection Source Registry
        internal bool IsSourceRegistered(CharacterTargetDetectionSourceSubBehaviourBase source)
        {
            return source != null && _detectedCharactersBySource.ContainsKey(source);
        }

        internal void RegisterDetectionSource(CharacterTargetDetectionSourceSubBehaviourBase source)
        {
            if (source == null) return;
            if (this.IsSourceRegistered(source)) return;

            _detectionSources.Add(source);

            _detectedCharactersBySource.Add(source, new HashSet<CharacterRootController>());
        }

        internal void UnregisterDetectionSource(CharacterTargetDetectionSourceSubBehaviourBase source)
        {
            if (source == null) return;

            if (source.IsOwnedBy(this))
            {
                source.Unbind(this);
            }

            _detectionSources.Remove(source);

            _detectedCharactersBySource.Remove(source);
        }

        internal void ResetDetectionSourceRegistry()
        {
            _detectionSources.Clear();

            _detectedCharactersBySource.Clear();
        }

        //  2. Physical Character Registration
        internal void RegisterCharacter(CharacterTargetDetectionSourceSubBehaviourBase source, CharacterRootController character)
        {
            if (!this.CanDetect) return;

            if (!this.IsSourceActive(source)) return;

            if (!this.IsPhysicalCandidate(character)) return;

            if (!_detectedCharactersBySource.TryGetValue(source, out HashSet<CharacterRootController> characters)) return;

            characters.Add(character);
        }

        internal void UnregisterCharacter(CharacterTargetDetectionSourceSubBehaviourBase source, CharacterRootController character)
        {
            if (source == null) return;
            if (!source.IsOwnedBy(this)) return;

            if (_detectedCharactersBySource.TryGetValue(source, out HashSet<CharacterRootController> characters))
            {
                characters.Remove(character);
            }
        }

        internal void ClearDetectedCharacters(CharacterTargetDetectionSourceSubBehaviourBase source)
        {
            if (source == null) return;
            if (!source.IsOwnedBy(this)) return;

            if (_detectedCharactersBySource.TryGetValue(source, out HashSet<CharacterRootController> characters))
            {
                characters.Clear();
            }
        }

        //  3. Detection Validation
        internal bool IsSourceActive(CharacterTargetDetectionSourceSubBehaviourBase source)
        {
            return source != null && source.IsOwnedBy(this) && source.IsDetectionActive;
        }
        internal bool IsPhysicalCandidate(CharacterRootController character)
        {
            return this.QueryHandler != null && this.QueryHandler.IsPhysicalCandidate(character);
        }

        // --- Helpers ---
        //  1. Character Collection
        private int CollectDetectedCharactersInternal(CharacterTargetDetectionRangeType? rangeType, HashSet<CharacterRootController> results, bool requireValidTarget, Predicate<CharacterRootController> additionalFilter)
        {
            if (this.QueryHandler == null)
            {
                results?.Clear();
                return 0;
            }

            return this.QueryHandler.CollectDetectedCharacters(rangeType, results, requireValidTarget, additionalFilter);
        }

        //  2. Sub-Behaviour Validation
        private bool AreSupportingSubBehavioursBound()
        {
            return this.CompositionHandler != null && this.CompositionHandler.IsOwnedBy(this) && this.QueryHandler != null && this.QueryHandler.IsOwnedBy(this) && this.SynchronizationHandler != null && this.SynchronizationHandler.IsOwnedBy(this);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            // a. Config
            if (this.CharacterRootController != null)
            {
                this.CacheConfigIfNull(this.CharacterRootController.ResolvedTargetDetectionConfig);
            }

            // b. Sub-Behaviours
            if (this.CompositionHandler == null || this.CompositionHandler.gameObject != this.gameObject)
            {
                _compositionHandler = this.GetComponent<CharacterTargetDetectionCompositionHandler>();
            }

            if (this.QueryHandler == null || this.QueryHandler.gameObject != this.gameObject)
            {
                _queryHandler = this.GetComponent<CharacterTargetDetectionQueryHandler>();
            }

            if (this.SynchronizationHandler == null || this.SynchronizationHandler.gameObject != this.gameObject)
            {
                _synchronizationHandler = this.GetComponent<CharacterTargetDetectionSynchronizationHandler>();
            }

            _detectionSources ??= new();
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.CompositionHandler == null)
            {
                Debug.LogError($"[{this.CharacterName}.{this.GetType().Name}] Missing {nameof(CharacterTargetDetectionCompositionHandler)}.", this);
            }

            if (this.QueryHandler == null)
            {
                Debug.LogError($"[{this.CharacterName}.{this.GetType().Name}] Missing {nameof(CharacterTargetDetectionQueryHandler)}.", this);
            }

            if (this.SynchronizationHandler == null)
            {
                Debug.LogError($"[{this.CharacterName}.{this.GetType().Name}] Missing {nameof(CharacterTargetDetectionSynchronizationHandler)}.", this);
            }

            if (this.Config != null && !this.Config.IsValid)
            {
                Debug.LogError($"[{this.CharacterName}.{this.GetType().Name}] Invalid Target Detection Config.", this);
            }
        }
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            // Bind supporting Sub-Behaviours before constructing any physical detection sources.
            this.QueryHandler?.Bind(this);
            this.SynchronizationHandler?.Bind(this);
            this.CompositionHandler?.Bind(this);
        }
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            this.IsDeathDisabled = false;

            _isCompositionReady = false;

            this.ReconcileDetectionSources();
        }
        protected override void InitializePregameplayState()
        {
            base.InitializePregameplayState();

            this.RequestPhysicalResynchronization();
        }
        protected override void CleanupStates()
        {
            _isCompositionReady = false;

            this.ClearAllTargets();

            base.CleanupStates();
        }
        protected override void UnbindInternalReferences()
        {
            _isCompositionReady = false;

            // Unbind physical detection sources first.
            foreach (CharacterTargetDetectionSourceSubBehaviourBase source in _detectionSources)
            {
                if (source == null) continue;

                source.Unbind(this);
            }

            this.ResetDetectionSourceRegistry();

            // Unbind supporting Sub-Behaviours afterward.
            this.CompositionHandler?.Unbind(this);
            this.SynchronizationHandler?.Unbind(this);
            this.QueryHandler?.Unbind(this);

            base.UnbindInternalReferences();
        }
    }
}