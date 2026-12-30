using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [Serializable]
    public class BossSpawnEntry : EnemySpawnEntry
    {
        // --- Data / Configs ---
        //  1. Boss Variant
        public BossVariantProfile BossVariant => this.EnemyVariant as BossVariantProfile;

        //  2. Spawn Conditions
        [Header("Configs - Boss Spawn Conditions")]
        [SerializeField]
        private List<GameConditionRequirementEntry> _spawnRequirements = new();
        public IReadOnlyList<GameConditionRequirementEntry> SpawnRequirements => _spawnRequirements;

        [SerializeField] private GameConditionCombinationType _conditionCombinationType = GameConditionCombinationType.All;
        private GameConditionCombinationType ConditionCombinationType => _conditionCombinationType;

        //  3. Defeat Condition
        [Header("Configs - Boss Defeat")]
        [SerializeField] private GameConditionKey _defeatConditionKey = GameConditionKey.None;
        public GameConditionKey DefeatConditionKey => _defeatConditionKey;

        // --- Public APIs ---
        //  1. Validation
        public override bool IsValid => base.IsValid && this.BossVariant != null && this.SpawnCount == 1 && this.DefeatConditionKey != GameConditionKey.None;

        //  2. Spawn Eligibility
        public bool CanSpawn(GameConditionController gameConditions)
        {
            if (!this.IsValid) return false;

            if (gameConditions == null || !gameConditions.HasValidConfiguration) return false;

            if (!gameConditions.ConditionStates.ContainsKey(this.DefeatConditionKey)) return false;

            // Defeat is a mandatory exclusion.
            if (gameConditions.GetConditionState(this.DefeatConditionKey)) return false;

            if (this.SpawnRequirements != null)
            {
                foreach (var requirement in this.SpawnRequirements)
                {
                    if (requirement == null) return false;
                    if (requirement.ConditionKey == GameConditionKey.None) return false;

                    if (!gameConditions.ConditionStates.ContainsKey(requirement.ConditionKey)) return false;
                }
            }

            return GameConditionEvaluator.AreConditionsSatisfied(this.SpawnRequirements, this.ConditionCombinationType, gameConditions);
        }

        //  3. Condition Relevance
        public bool IsAffectedByCondition(GameConditionKey conditionKey)
        {
            if (conditionKey == GameConditionKey.None) return false;

            if (conditionKey == this.DefeatConditionKey) return true;

            if (this.SpawnRequirements == null) return false;

            foreach (var requirement in this.SpawnRequirements)
            {
                if (requirement == null) continue;

                if (requirement.ConditionKey == conditionKey) return true;
            }

            return false;
        }
    }
}