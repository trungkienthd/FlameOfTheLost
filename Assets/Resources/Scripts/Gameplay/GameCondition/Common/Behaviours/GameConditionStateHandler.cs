using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public sealed class GameConditionStateHandler : GameConditionSubBehaviourBase
    {
        // --- Runtime ---
        //  1. Initial State Lookup
        private readonly Dictionary<GameConditionKey, GameConditionInitialStateEntry> _initialStateLookup = new();
        private Dictionary<GameConditionKey, GameConditionInitialStateEntry> InitialStateLookup => _initialStateLookup;

        //  2. Scene Name Lookup
        private readonly Dictionary<GameConditionKey, string> _sceneNameLookup = new();
        private Dictionary<GameConditionKey, string> SceneNameLookup => _sceneNameLookup;

        //  3. Configuration State
        private bool _hasValidConfiguration;
        public bool HasValidConfiguration => _hasValidConfiguration;

        // --- Public APIs ---
        //  1. State Queries
        public bool GetConditionState(GameConditionKey conditionKey)
        {
            if (!this.EnsureBound()) return false;
            if (conditionKey == GameConditionKey.None) return false;

            if (!this.GameConditionController.ConditionStates.TryGetValue(conditionKey, out bool value)) return false;

            return value;
        }

        public bool GetInitialConditionState(GameConditionKey conditionKey)
        {
            if (!this.EnsureBound()) return false;
            if (conditionKey == GameConditionKey.None) return false;

            if (!this.InitialStateLookup.TryGetValue(conditionKey, out GameConditionInitialStateEntry entry)) return false;

            return entry.InitialValue;
        }

        public GameConditionPersistenceType GetConditionPersistenceType(GameConditionKey conditionKey)
        {
            if (!this.EnsureBound()) return GameConditionPersistenceType.Persistent;

            if (this.InitialStateLookup.TryGetValue(conditionKey, out GameConditionInitialStateEntry entry))
            {
                return entry.PersistenceType == GameConditionPersistenceType.Transient
                    ? GameConditionPersistenceType.Transient
                    : GameConditionPersistenceType.Persistent;
            }

            // Conditions without explicit configurations remain Persistent for backward compatibility.
            return GameConditionPersistenceType.Persistent;
        }

        public string GetConditionSceneName(GameConditionKey conditionKey)
        {
            if (!this.EnsureBound()) return string.Empty;

            if (this.SceneNameLookup.TryGetValue(conditionKey, out string sceneName))
            {
                return sceneName;
            }

            // An empty scene name represents global scope.
            return string.Empty;
        }

        public bool IsGlobalCondition(GameConditionKey conditionKey)
        {
            if (!this.EnsureBound()) return false;
            if (conditionKey == GameConditionKey.None) return false;

            return string.IsNullOrEmpty(this.GetConditionSceneName(conditionKey));
        }

        //  2. State Updates
        //      2.1. Individual State Updates
        public void SetConditionState(GameConditionKey conditionKey, bool value)
        {
            if (!this.EnsureBound()) return;
            if (conditionKey == GameConditionKey.None) return;

            GameConditionStateMap states = this.GameConditionController.MutableConditionStates;

            bool hasExistingValue = states.TryGetValue(conditionKey, out bool currentValue);

            if (hasExistingValue && currentValue == value) return;

            states[conditionKey] = value;

            this.RefreshRuntimeDebugEntries();

            this.GameConditionController.PublishConditionStateChanged(conditionKey, value);
        }

        //      2.2. Condition Operation Validation
        public bool CanApplyConditionOperations(IReadOnlyList<GameConditionOperationEntry> operations)
        {
            if (!this.EnsureBound()) return false;
            if (operations == null || operations.Count == 0) return false;

            HashSet<GameConditionKey> operationKeys = new();

            for (int i = 0; i < operations.Count; i++)
            {
                GameConditionOperationEntry operation = operations[i];

                if (operation == null) return false;
                if (operation.ConditionKey == GameConditionKey.None) return false;
                if (!operationKeys.Add(operation.ConditionKey)) return false;
            }

            return true;
        }

        //      2.3. Condition Operation Execution
        public bool TryApplyConditionOperations(IReadOnlyList<GameConditionOperationEntry> operations)
        {
            if (!this.CanApplyConditionOperations(operations)) return false;

            GameConditionStateMap states = this.GameConditionController.MutableConditionStates;

            List<GameConditionOperationEntry> changedOperations = new();

            // a. Apply all configured condition states.
            for (int i = 0; i < operations.Count; i++)
            {
                GameConditionOperationEntry operation = operations[i];

                GameConditionKey conditionKey = operation.ConditionKey;
                bool value = operation.Value;

                bool hasExistingValue = states.TryGetValue(conditionKey, out bool currentValue);

                if (hasExistingValue && currentValue == value) continue;

                states[conditionKey] = value;

                changedOperations.Add(operation);
            }

            // b. No state changes are necessary.
            if (changedOperations.Count == 0) return true;

            // c. Synchronize the Inspector representation once.
            this.RefreshRuntimeDebugEntries();

            // d. Publish events after all operations have been applied.
            for (int i = 0; i < changedOperations.Count; i++)
            {
                GameConditionOperationEntry operation = changedOperations[i];

                bool currentValue = this.GetConditionState(operation.ConditionKey);

                // An earlier synchronous event subscriber may have modified this condition again.
                if (currentValue != operation.Value) continue;

                this.GameConditionController.PublishConditionStateChanged(operation.ConditionKey, operation.Value);
            }

            return true;
        }

        //  3. Reset
        //      3.1. Full Reset
        public void ResetConditions()
        {
            if (!this.EnsureBound()) return;
            if (!this.HasValidConfiguration) return;

            List<GameConditionKey> previousConditionKeys = new(this.GameConditionController.ConditionStates.Keys);

            this.RebuildDefaultConditionStates();

            this.RefreshRuntimeDebugEntries();

            this.PublishAllConditionStates(previousConditionKeys);
        }

        //      3.2. Selected Condition Reset
        public void ResetConditions(IReadOnlyList<GameConditionKey> conditionKeys)
        {
            if (!this.EnsureBound()) return;
            if (!this.HasValidConfiguration) return;
            if (conditionKeys == null || conditionKeys.Count == 0) return;

            this.ResetSelectedConditionStates(conditionKeys);
        }

        //      3.3. All Transient Conditions Reset
        public void ResetTransientConditions()
        {
            if (!this.EnsureBound()) return;
            if (!this.HasValidConfiguration) return;

            this.ResetTransientConditionStates();
        }

        //      3.4. Scene-Specific Transient Conditions Reset
        public void ResetTransientConditionsForScene(string sceneName)
        {
            if (!this.EnsureBound()) return;
            if (!this.HasValidConfiguration) return;

            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(GameConditionStateHandler)}] Cannot reset scene-specific conditions using an empty scene name.", this);
                return;
            }

            this.ResetTransientConditionStates(sceneName);
        }

        // --- Internal APIs ---
        //  1. Runtime State Initialization
        internal void InitializeConditionStates()
        {
            if (!this.EnsureBound()) return;

            this.RebuildInitialStateLookup();

            if (!this.HasValidConfiguration) return;

            this.RebuildDefaultConditionStates();

            this.RefreshRuntimeDebugEntries();
        }

        //  2. Save Restoration Support
        internal void RestoreConditionStates(IReadOnlyDictionary<GameConditionKey, bool> savedStates, string destinationSceneName = null)
        {
            if (!this.EnsureBound()) return;
            if (!this.HasValidConfiguration) return;

            // a. Capture previously registered condition keys.
            List<GameConditionKey> previousConditionKeys = new(this.GameConditionController.ConditionStates.Keys);

            // b. Preserve transient states belonging to other scenes when restoring data for a scene transition.
            Dictionary<GameConditionKey, bool> preservedTransientStates = new();

            if (!string.IsNullOrEmpty(destinationSceneName))
            {
                foreach (KeyValuePair<GameConditionKey, bool> pair in this.GameConditionController.ConditionStates)
                {
                    GameConditionKey conditionKey = pair.Key;

                    if (conditionKey == GameConditionKey.None) continue;

                    if (this.GetConditionPersistenceType(conditionKey) != GameConditionPersistenceType.Transient) continue;

                    if (this.ShouldResetTransientCondition(conditionKey, destinationSceneName)) continue;

                    preservedTransientStates[conditionKey] = pair.Value;
                }
            }

            // c. Initialize all conditions to their default values.
            this.RebuildDefaultConditionStates();

            GameConditionStateMap states = this.GameConditionController.MutableConditionStates;

            // d. Restore transient states belonging to other scenes.
            foreach (KeyValuePair<GameConditionKey, bool> pair in preservedTransientStates)
            {
                states[pair.Key] = pair.Value;
            }

            // e. Restore saved Persistent conditions only.
            if (savedStates != null)
            {
                foreach (KeyValuePair<GameConditionKey, bool> pair in savedStates)
                {
                    if (pair.Key == GameConditionKey.None) continue;

                    if (this.GetConditionPersistenceType(pair.Key) != GameConditionPersistenceType.Persistent) continue;

                    states[pair.Key] = pair.Value;
                }
            }

            // f. Synchronize the Inspector representation.
            this.RefreshRuntimeDebugEntries();

            // g. Publish the final restored condition states.
            this.PublishAllConditionStates(previousConditionKeys);
        }

        // --- Helpers ---
        //  1. Initial State Configuration
        private void RebuildInitialStateLookup()
        {
            this.InitialStateLookup.Clear();
            this.SceneNameLookup.Clear();

            _hasValidConfiguration = false;

            if (this.Config == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(GameConditionStateHandler)}] {nameof(GameConditionSystemConfig)} is missing.", this);
                return;
            }

            bool isValid = true;

            // a. Register global condition definitions.
            if (!this.RegisterInitialStateEntries(this.Config.InitialStateEntries, string.Empty))
            {
                isValid = false;
            }

            // b. Register scene-specific condition definitions.
            IReadOnlyList<GameConditionSceneEntry> sceneConfigs = this.Config.SceneConfigs;

            HashSet<string> registeredSceneNames = new(StringComparer.Ordinal);

            if (sceneConfigs != null)
            {
                for (int i = 0; i < sceneConfigs.Count; i++)
                {
                    GameConditionSceneEntry sceneConfig = sceneConfigs[i];

                    if (sceneConfig == null) continue;

                    string sceneName = sceneConfig.SceneName;

                    if (string.IsNullOrWhiteSpace(sceneName))
                    {
                        Debug.LogError($"[{this.gameObject.name}.{nameof(GameConditionStateHandler)}] Scene configuration at index {i} has no valid scene name.", this);

                        isValid = false;

                        continue;
                    }

                    if (!registeredSceneNames.Add(sceneName))
                    {
                        Debug.LogError($"[{this.gameObject.name}.{nameof(GameConditionStateHandler)}] Duplicate scene configuration: '{sceneName}'.", this);

                        isValid = false;

                        continue;
                    }

                    if (!this.RegisterInitialStateEntries(sceneConfig.InitialStateEntries, sceneName))
                    {
                        isValid = false;
                    }
                }
            }

            _hasValidConfiguration = isValid;
        }

        private bool RegisterInitialStateEntries(IReadOnlyList<GameConditionInitialStateEntry> initialStates, string sceneName)
        {
            if (initialStates == null) return true;

            bool isValid = true;

            string scopeName = string.IsNullOrEmpty(sceneName)
                ? "Global"
                : sceneName;

            for (int i = 0; i < initialStates.Count; i++)
            {
                GameConditionInitialStateEntry entry = initialStates[i];

                if (entry == null) continue;

                GameConditionKey conditionKey = entry.ConditionKey;

                if (conditionKey == GameConditionKey.None || !Enum.IsDefined(typeof(GameConditionKey), conditionKey))
                {
                    Debug.LogError($"[{this.gameObject.name}.{nameof(GameConditionStateHandler)}] Invalid condition key in scope '{scopeName}' at index {i}.", this);

                    isValid = false;

                    continue;
                }

                if (entry.PersistenceType != GameConditionPersistenceType.Persistent && entry.PersistenceType != GameConditionPersistenceType.Transient)
                {
                    Debug.LogError($"[{this.gameObject.name}.{nameof(GameConditionStateHandler)}] Invalid persistence type for condition '{conditionKey}'.", this);

                    isValid = false;

                    continue;
                }

                // Each condition key must have exactly one configuration.
                if (this.InitialStateLookup.ContainsKey(conditionKey))
                {
                    Debug.LogError($"[{this.gameObject.name}.{nameof(GameConditionStateHandler)}] Duplicate condition configuration: '{conditionKey}' in scope '{scopeName}'.", this);

                    isValid = false;

                    continue;
                }

                // Register initial state and persistence configuration.
                this.InitialStateLookup.Add(conditionKey, entry);

                // Only scene-specific conditions require a scene lookup entry.
                if (!string.IsNullOrEmpty(sceneName))
                {
                    this.SceneNameLookup.Add(conditionKey, sceneName);
                }
            }

            return isValid;
        }

        private void RebuildDefaultConditionStates()
        {
            GameConditionStateMap states = this.GameConditionController.MutableConditionStates;

            states.Clear();

            foreach (KeyValuePair<GameConditionKey, GameConditionInitialStateEntry> pair in this.InitialStateLookup)
            {
                states[pair.Key] = pair.Value.InitialValue;
            }
        }

        //  2. Selected Condition Reset
        private void ResetSelectedConditionStates(IReadOnlyList<GameConditionKey> conditionKeys)
        {
            if (conditionKeys == null || conditionKeys.Count == 0) return;

            GameConditionStateMap states = this.GameConditionController.MutableConditionStates;

            HashSet<GameConditionKey> registeredKeys = new();
            List<GameConditionKey> changedKeys = new();

            // a. Reset all selected conditions.
            for (int i = 0; i < conditionKeys.Count; i++)
            {
                GameConditionKey conditionKey = conditionKeys[i];

                if (conditionKey == GameConditionKey.None) continue;
                if (!registeredKeys.Add(conditionKey)) continue;

                bool initialValue = this.GetInitialConditionState(conditionKey);

                bool hasExistingValue = states.TryGetValue(conditionKey, out bool currentValue);

                // An unregistered condition has the effective value false.
                if (!hasExistingValue && !initialValue) continue;
                if (hasExistingValue && currentValue == initialValue) continue;

                states[conditionKey] = initialValue;

                changedKeys.Add(conditionKey);
            }

            // b. No condition states were changed.
            if (changedKeys.Count == 0) return;

            // c. Update the Inspector once.
            this.RefreshRuntimeDebugEntries();

            // d. Publish after all selected conditions have been reset.
            this.PublishConditionStates(changedKeys);
        }

        //  3. Transient Condition Reset
        private void ResetTransientConditionStates(string sceneName = null)
        {
            List<GameConditionKey> transientConditionKeys = new();

            foreach (KeyValuePair<GameConditionKey, GameConditionInitialStateEntry> pair in this.InitialStateLookup)
            {
                if (!this.ShouldResetTransientCondition(pair.Key, sceneName)) continue;

                transientConditionKeys.Add(pair.Key);
            }

            this.ResetSelectedConditionStates(transientConditionKeys);
        }

        private bool ShouldResetTransientCondition(GameConditionKey conditionKey, string sceneName)
        {
            if (this.GetConditionPersistenceType(conditionKey) != GameConditionPersistenceType.Transient) return false;

            // No specified scene means all transient conditions.
            if (sceneName == null) return true;

            string conditionSceneName = this.GetConditionSceneName(conditionKey);

            // Global transient conditions are affected by every scene refresh.
            if (string.IsNullOrEmpty(conditionSceneName)) return true;

            // Scene-specific transient conditions are affected only when their associated scene is refreshed.
            return string.Equals(conditionSceneName, sceneName, StringComparison.Ordinal);
        }

        //  4. Inspector / Debug State
        private void RefreshRuntimeDebugEntries()
        {
            if (!this.EnsureBound()) return;

            List<GameConditionStateEntry> debugEntries = this.GameConditionController.MutableConditionStateEntries;

            debugEntries.Clear();

            foreach (KeyValuePair<GameConditionKey, bool> pair in this.GameConditionController.ConditionStates)
            {
                if (pair.Key == GameConditionKey.None) continue;

                GameConditionPersistenceType persistenceType = this.GetConditionPersistenceType(pair.Key);

                GameConditionStateEntry entry = new(pair.Key, pair.Value, persistenceType);

                debugEntries.Add(entry);
            }
        }

        //  5. State Publishing
        private void PublishAllConditionStates(IReadOnlyList<GameConditionKey> previousConditionKeys = null)
        {
            if (!this.EnsureBound()) return;

            // a. Capture the current condition keys.
            List<GameConditionKey> conditionKeys = new(this.GameConditionController.ConditionStates.Keys);

            HashSet<GameConditionKey> registeredKeys = new(conditionKeys);

            // b. Include previously registered conditions that no longer exist in the current condition map.
            if (previousConditionKeys != null)
            {
                foreach (GameConditionKey conditionKey in previousConditionKeys)
                {
                    if (conditionKey == GameConditionKey.None) continue;
                    if (!registeredKeys.Add(conditionKey)) continue;

                    conditionKeys.Add(conditionKey);
                }
            }

            // c. Publish the authoritative current values.
            this.PublishConditionStates(conditionKeys);
        }

        private void PublishConditionStates(IReadOnlyList<GameConditionKey> conditionKeys)
        {
            if (!this.EnsureBound()) return;
            if (conditionKeys == null) return;

            for (int i = 0; i < conditionKeys.Count; i++)
            {
                GameConditionKey conditionKey = conditionKeys[i];

                if (conditionKey == GameConditionKey.None) continue;

                bool value = this.GetConditionState(conditionKey);

                this.GameConditionController.PublishConditionStateChanged(conditionKey, value);
            }
        }
    }
}