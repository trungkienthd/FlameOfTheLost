using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class PlayerGameConditionTriggerController : FOTLMonoBehaviour, IWorldRefreshable
    {
        // --- Configs ---
        [Header("Activation Condition")]
        [SerializeField] private GameConditionKey _activationConditionKey = GameConditionKey.None;

        [Header("Activation Requirements")]
        [SerializeField] private List<GameConditionRequirementEntry> _activationRequirements = new();

        [SerializeField]
        private GameConditionCombinationType _conditionCombinationType = GameConditionCombinationType.All;

        // --- Runtime ---
        private bool _hasReconciledWorld;

        // --- Public APIs ---
        //  1. World Refresh
        public int WorldRefreshPriority => 110;
        public void RefreshWorldContent(WorldRefreshContext context)
        {
            _hasReconciledWorld = true;
        }

        // --- Unity Callbacks ---
        private void OnTriggerEnter2D(Collider2D other)
        {
            this.TryActivate(other);
        }
        private void OnTriggerStay2D(Collider2D other)
        {
            this.TryActivate(other);
        }

        // --- Helpers ---
        private void TryActivate(Collider2D other)
        {
            if (!_hasReconciledWorld) return;
            if (!this.isActiveAndEnabled) return;

            PlayerRootController player = other.GetComponentInParent<PlayerRootController>();

            if (player == null || !player.IsAlive) return;
            if (other != player.MainCollider2D) return;

            GameConditionController gameConditions = GameConditionController.Instance;

            if (gameConditions == null) return;
            if (!gameConditions.HasValidConfiguration) return;

            if (_activationConditionKey == GameConditionKey.None) return;

            if (!gameConditions.ConditionStates.ContainsKey(_activationConditionKey)) return;

            if (gameConditions.GetConditionState(_activationConditionKey)) return;

            foreach (var requirement in _activationRequirements)
            {
                if (requirement == null) return;

                if (!gameConditions.ConditionStates.ContainsKey(requirement.ConditionKey)) return;
            }

            if (!GameConditionEvaluator.AreConditionsSatisfied(_activationRequirements, _conditionCombinationType, gameConditions)) return;

            gameConditions.SatisfyCondition(_activationConditionKey);
        }
    }
}