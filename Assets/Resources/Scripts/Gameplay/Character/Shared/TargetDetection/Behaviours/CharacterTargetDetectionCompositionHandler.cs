using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [DisallowMultipleComponent]
    public class CharacterTargetDetectionCompositionHandler : CharacterTargetDetectionSubBehaviourBase
    {
        // --- Runtime ---
        private readonly List<Transform> _existingChildren = new();

        private readonly Dictionary<CharacterTargetDetectionRangeType, CharacterTargetDetectionTriggerController> _reusableSources = new();

        private readonly HashSet<CharacterTargetDetectionSourceSubBehaviourBase> _retainedSources = new();

        private readonly HashSet<GameObject> _retiredChildren = new();

        // --- Internal APIs ---
        //  1. Composition
        internal bool ReconcileDetectionSources()
        {
            if (!this.EnsureBound()) return false;

            this.ClearTemporaryCollections();

            _retiredChildren.RemoveWhere(child => child == null);

            bool hasValidConfig = this.CharacterRootController != null && this.Config != null && this.Config.IsValid;

            this.CacheExistingChildren();

            this.ValidateExistingChildren(hasValidConfig);

            this.RemoveObsoleteOwnership();

            this.TargetDetectionHandler.ResetDetectionSourceRegistry();

            if (!hasValidConfig)
            {
                Debug.LogError($"[{this.TargetDetectionHandler.CharacterName}.{this.GetType().Name}] Cannot build Target Detection: missing or invalid config/owner.", this);

                this.ClearTemporaryCollections();

                return false;
            }

            this.BuildDetectionSources();

            this.ClearTemporaryCollections();

            return true;
        }

        // --- Helpers ---
        //  1. Existing Children
        private void CacheExistingChildren()
        {
            _existingChildren.Clear();

            foreach (Transform child in this.TargetDetectionHandler.transform)
            {
                if (child == null) continue;

                if (_retiredChildren.Contains(child.gameObject)) continue;

                _existingChildren.Add(child);
            }
        }

        private void ValidateExistingChildren(bool hasValidConfig)
        {
            foreach (Transform child in _existingChildren)
            {
                if (child == null) continue;

                CharacterTargetDetectionTriggerController source =child.GetComponent< CharacterTargetDetectionTriggerController>();

                if (hasValidConfig && this.TryRetainSource(source)) continue;

                this.RetireDetectionChild(child.gameObject);
            }
        }

        private bool TryRetainSource(CharacterTargetDetectionTriggerController source)
        {
            if (source == null) return false;

            if (!source.IsOwnedBy(this.TargetDetectionHandler)) return false;

            if (!this.TargetDetectionHandler.IsSourceRegistered(source)) return false;

            if (!this.TargetDetectionHandler.TryGetTriggerConfig(source.RangeType, out CharacterTargetDetectionTriggerConfig config)) return false;

            if (!source.CanReuse(config)) return false;

            if (_reusableSources.ContainsKey(source.RangeType)) return false;

            _reusableSources.Add(source.RangeType, source);

            _retainedSources.Add(source);

            return true;
        }

        //  2. Ownership
        private void RemoveObsoleteOwnership()
        {
            IReadOnlyList<CharacterTargetDetectionSourceSubBehaviourBase> sources = this.TargetDetectionHandler.DetectionSources;

            foreach (CharacterTargetDetectionSourceSubBehaviourBase source in sources)
            {
                if (source == null) continue;

                if (_retainedSources.Contains(source)) continue;

                if (!source.IsOwnedBy(this.TargetDetectionHandler)) continue;

                source.Unbind(this.TargetDetectionHandler);
            }
        }

        //  3. Source Construction
        private void BuildDetectionSources()
        {
            foreach (CharacterTargetDetectionTriggerConfig config in this.Config.TriggerConfigs)
            {
                this.BuildDetectionSource(config);
            }
        }

        private void BuildDetectionSource(CharacterTargetDetectionTriggerConfig config)
        {
            if (config == null) return;

            CharacterTargetDetectionTriggerController source = this.ResolveDetectionSource(config.RangeType);
            if (source == null) return;

            // Keep the source inactive throughout configuration.
            source.gameObject.SetActive(false);

            this.TargetDetectionHandler.RegisterDetectionSource(source);

            source.Bind(this.TargetDetectionHandler);

            if (!source.ConfigureFromBrain())
            {
                this.TargetDetectionHandler.UnregisterDetectionSource(source);

                this.RetireDetectionChild(source.gameObject);

                return;
            }

            source.enabled = true;

            source.gameObject.SetActive(true);
        }

        private CharacterTargetDetectionTriggerController ResolveDetectionSource(CharacterTargetDetectionRangeType rangeType)
        {
            if (_reusableSources.TryGetValue(rangeType, out CharacterTargetDetectionTriggerController source))
            {
                if (source != null) return source;
            }

            return this.CreateDetectionSource(rangeType);
        }

        private CharacterTargetDetectionTriggerController CreateDetectionSource(CharacterTargetDetectionRangeType rangeType)
        {
            GameObject child = new GameObject($"{rangeType}DetectionTrigger");

            // Prevent Awake and OnEnable from running before runtime configuration and binding are completed.
            child.SetActive(false);

            child.transform.SetParent(this.TargetDetectionHandler.transform, false);

            child.layer = this.TargetDetectionHandler.gameObject.layer;

            CharacterTargetDetectionTriggerController source = child.AddComponent<CharacterTargetDetectionTriggerController>();

            source.InitializeRangeType(rangeType);

            return source;
        }

        //  4. Source Retirement
        private void RetireDetectionChild(GameObject child)
        {
            if (child == null) return;

            if (!_retiredChildren.Add(child)) return;

            // Destroy is deferred. Deactivate immediately.
            child.SetActive(false);

            CharacterTargetDetectionSourceSubBehaviourBase[] sources = child.GetComponentsInChildren<CharacterTargetDetectionSourceSubBehaviourBase>(true);

            foreach (CharacterTargetDetectionSourceSubBehaviourBase source in sources)
            {
                if (source == null) continue;
                if (!source.IsOwnedBy(this.TargetDetectionHandler)) continue;

                source.Unbind(this.TargetDetectionHandler);
            }

            UnityEngine.Object.Destroy(child);
        }

        //  5. Temporary State
        private void ClearTemporaryCollections()
        {
            _existingChildren.Clear();

            _reusableSources.Clear();

            _retainedSources.Clear();
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CleanupStates()
        {
            this.ClearTemporaryCollections();

            _retiredChildren.Clear();

            base.CleanupStates();
        }
    }
}