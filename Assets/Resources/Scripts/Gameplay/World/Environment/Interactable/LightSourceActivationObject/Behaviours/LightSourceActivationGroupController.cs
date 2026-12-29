using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public class LightSourceActivationGroupController : FOTLMonoBehaviour,
        IWorldRefreshable
    {
        // --- References ---
        [Header("References - Activation Objects")]
        [SerializeField] private List<LightSourceActivationObjectController> _activationObjects = new();
        private IReadOnlyList<LightSourceActivationObjectController> ActivationObjects => _activationObjects;

        private GameConditionController GameConditions => GameConditionController.Instance;

        // --- Data / Configs ---
        [Header("Configs - Completion Condition")]
        [SerializeField] private GameConditionKey _completionConditionKey = GameConditionKey.None;
        private GameConditionKey CompletionConditionKey => _completionConditionKey;

        // --- Public APIs ---
        //  1. IWorldRefreshable implementation
        public int WorldRefreshPriority => 40;
        public void RefreshWorldContent(WorldRefreshContext context)
        {
            if (!this.HasValidConfiguration())
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(LightSourceActivationGroupController)}] Invalid activation group configuration.", this);
                return;
            }

            // a. Restore individual scene representations.
            foreach (var activationObject in this.ActivationObjects)
            {
                activationObject.RefreshActivationState();
            }

            // b. Reconcile the aggregate condition.
            this.EvaluateCompletionCondition();
        }

        // --- Helpers ---
        //  1. Completion Evaluation
        private void EvaluateCompletionCondition()
        {
            if (!this.HasValidConfiguration()) return;

            bool allActivated = true;

            foreach (var activationObject in this.ActivationObjects)
            {
                if (activationObject.IsActivated) continue;

                allActivated = false;
                break;
            }

            this.GameConditions.SetConditionState(this.CompletionConditionKey, allActivated);
        }

        //  2. Event Handling
        private void HandleObjectActivated(LightSourceActivationObjectController activationObject)
        {
            this.EvaluateCompletionCondition();
        }

        //  3. Configuration Validation
        private bool HasValidConfiguration()
        {
            if (this.GameConditions == null) return false;

            if (!this.GameConditions.HasValidConfiguration) return false;

            if (this.CompletionConditionKey == GameConditionKey.None) return false;

            if (!this.GameConditions.ConditionStates.ContainsKey(this.CompletionConditionKey)) return false;

            if (_activationObjects == null || this.ActivationObjects.Count == 0) return false;

            HashSet<GameConditionKey> registeredKeys = new();

            foreach (var activationObject in this.ActivationObjects)
            {
                if (activationObject == null) return false;
                if (!activationObject.HasValidConfiguration()) return false;

                GameConditionKey key = activationObject.ActivationConditionKey;
                if (key == this.CompletionConditionKey) return false;
                if (!registeredKeys.Add(key)) return false;

                if (this.GameConditions.GetConditionPersistenceType(key) != this.GameConditions.GetConditionPersistenceType(this.CompletionConditionKey))
                {
                    return false;
                }
            }

            return true;
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            if (_activationObjects == null) return;

            foreach (var activationObject in this.ActivationObjects)
            {
                if (activationObject == null) continue;

                activationObject.Activated += this.HandleObjectActivated;
            }
        }
        protected override void UnbindInternalReferences()
        {
            if (_activationObjects != null)
            {
                foreach (var activationObject in this.ActivationObjects)
                {
                    if (activationObject == null) continue;

                    activationObject.Activated -= this.HandleObjectActivated;
                }
            }

            base.UnbindInternalReferences();
        }
    }
}