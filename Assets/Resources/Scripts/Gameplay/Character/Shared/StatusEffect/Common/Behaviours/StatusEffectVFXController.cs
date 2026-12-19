using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public sealed class StatusEffectVFXController : StatusEffectSubBehaviourBase
    {
        // --- References ---
        [Header("References - VFX")]
        [SerializeField] private GameObject _statusEffectVFXInstancePrefab;
        [SerializeField] private Transform _statusEffectVFXHolder;
        internal GameObject StatusEffectVFXInstancePrefab => _statusEffectVFXInstancePrefab;
        internal Transform StatusEffectVFXHolder => _statusEffectVFXHolder;

        // --- Runtime ---
        private readonly Dictionary<uint, StatusEffectVFXHandler> _instances = new();
        public IReadOnlyDictionary<uint, StatusEffectVFXHandler> Instances => _instances;

        // --- Internal APIs ---
        // 1. Initialization
        internal void InitializeVisualReferences()
        {
            if (!this.EnsureBound()) return;

            if (this.StatusEffectVFXHolder == null)
            {
                _statusEffectVFXHolder = this.CharacterRootController?.StatusEffectVFXHolder;
            }

            if (this.StatusEffectVFXInstancePrefab == null)
            {
                _statusEffectVFXInstancePrefab = UnityEngine.Resources.Load<GameObject>("Prefabs/StatusEffectVFXInstance");
            }

            if (this.StatusEffectVFXHolder == null || this.StatusEffectVFXInstancePrefab == null)
            {
                Debug.LogWarning($"[{this.BrainBehaviour.CharacterName}.{nameof(StatusEffectVFXController)}] Status Effect VFX holder or prefab is missing.", this);
            }
        }

        // 2. Runtime Synchronization
        internal void Synchronize()
        {
            if (!this.EnsureBound()) return;

            var activeRuntimeIDs = new HashSet<uint>();

            // Snapshot protects iteration from runtime list changes.
            var effects = new List<RuntimeStatusEffect>(this.RuntimeStatusEffects);

            foreach (var effect in effects)
            {
                if (effect == null || !effect.IsActive) continue;
                if (effect.Profile.VFXClip == null) continue;

                activeRuntimeIDs.Add(effect.RuntimeID);
            }

            // Identify obsolete or destroyed instances.
            var removedRuntimeIDs = new List<uint>();

            foreach (var pair in this.Instances)
            {
                if (!activeRuntimeIDs.Contains(pair.Key) || pair.Value == null)
                {
                    removedRuntimeIDs.Add(pair.Key);
                }
            }

            // Remove obsolete instances.
            foreach (uint runtimeID in removedRuntimeIDs)
            {
                this.Remove(runtimeID);
            }

            if (this.StatusEffectVFXHolder == null || this.StatusEffectVFXInstancePrefab == null) return;

            // Instantiate missing VFX.
            foreach (var effect in effects)
            {
                if (effect == null) continue;

                if (!activeRuntimeIDs.Contains(effect.RuntimeID)) continue;

                if (this.Instances.ContainsKey(effect.RuntimeID)) continue;

                this.Create(effect);
            }
        }

        // 3. Clear All Instances
        internal void Clear()
        {
            foreach (var handler in this.Instances.Values)
            {
                if (handler == null) continue;

                handler.gameObject.SetActive(false);

                UnityEngine.Object.Destroy(handler.gameObject);
            }

            _instances.Clear();
        }

        // --- Helpers ---
        // 1. Instance Creation
        private void Create(RuntimeStatusEffect effect)
        {
            CharacterRootController root = this.CharacterRootController;

            if (root == null || root.VisualController == null || root.VisualController.SpriteRenderer == null) return;

            GameObject instance = UnityEngine.Object.Instantiate(this.StatusEffectVFXInstancePrefab, this.StatusEffectVFXHolder);

            instance.name = $"StatusEffectVFX_{effect.Profile.name}_{effect.RuntimeID}";

            StatusEffectVFXHandler handler = instance.GetComponent<StatusEffectVFXHandler>();

            if (handler == null)
            {
                UnityEngine.Object.Destroy(instance);

                Debug.LogError($"[{this.BrainBehaviour.CharacterName}.{nameof(StatusEffectVFXController)}] VFX prefab has no " + $"{nameof(StatusEffectVFXHandler)}.", this);
                return;
            }

            handler.Initialize(effect.RuntimeID, effect.Profile, root.CharacterRoot, root.VisualController.SpriteRenderer.sortingOrder);

            _instances.Add(effect.RuntimeID, handler);
        }

        // 2. Instance Removal
        private void Remove(uint runtimeID)
        {
            if (!_instances.TryGetValue(runtimeID, out var handler)) return;

            _instances.Remove(runtimeID);

            if (handler != null)
            {
                handler.gameObject.SetActive(false);

                UnityEngine.Object.Destroy(handler.gameObject);
            }
        }

        // --- Binding Hooks ---
        protected override void OnUnbinding(StatusEffectController brainBehaviour)
        {
            this.Clear();

            base.OnUnbinding(brainBehaviour);
        }
    }
}