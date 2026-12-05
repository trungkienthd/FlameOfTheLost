using System;
using UnityEngine;

namespace FlameOfTheLost
{
    [Serializable]
    public class NPCSpawnConditionRequirement
    {
        // --- Configs ---
        [Header("Configs - Condition")]
        [SerializeField] private GameConditionKey _conditionKey;
        [SerializeField] private bool _expectedValue = true;
        public GameConditionKey ConditionKey => _conditionKey;
        public bool ExpectedValue => _expectedValue;

        // --- Public APIs ---
        public bool IsSatisfied(GameConditionController conditions)
        {
            if (conditions == null) return false;

            if (this.ConditionKey == GameConditionKey.None) return false;

            return conditions.GetConditionState(this.ConditionKey) == this.ExpectedValue;
        }
    }
}
