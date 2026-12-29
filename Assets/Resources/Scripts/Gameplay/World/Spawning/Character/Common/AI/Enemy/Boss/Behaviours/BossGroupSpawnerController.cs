using UnityEngine;

namespace FlameOfTheLost
{
    public class BossGroupSpawnerController : EnemyGroupSpawnerController<BossSpawnEntry>
    {
        // --- References ---
        private GameConditionController GameConditions
        {
            get;
            set;
        }

        // --- Runtime ---
        private bool _hasReconciledWorld;
        private bool _spawnEvaluationRequested;

        // --- Unity Callbacks ---
        private void LateUpdate()
        {
            if (!_hasReconciledWorld) return;
            if (!_spawnEvaluationRequested) return;

            _spawnEvaluationRequested = false;

            this.EvaluateBossSpawns();
        }

        // --- Helpers ---
        //  1. Runtime Spawn Evaluation
        private void EvaluateBossSpawns()
        {
            if (this.GameConditions == null) return;

            this.SpawnCharacters( spawnEntry =>spawnEntry is BossSpawnEntry bossEntry && bossEntry.CanSpawn(this.GameConditions));
        }

        //  2. Entry Spawning
        protected override void SpawnFromEntry(CharacterAIDefaultSpawnPointController spawnPoint, CharacterAISpawnEntry spawnEntry)
        {
            // Prevent spawning before authoritative world restoration.
            if (!_hasReconciledWorld) return;

            if (spawnPoint is not BossDefaultSpawnPointController) return;

            if (spawnEntry is not BossSpawnEntry bossEntry) return;

            if (!bossEntry.CanSpawn(this.GameConditions)) return;

            GameObject prefab = bossEntry.CharacterAIVariant?.CharacterProfile?.Prefab;
            if (prefab == null || prefab.GetComponentInChildren<BossRootController>(true) == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] Boss prefab requires a {nameof(BossRootController)}.", this);
                return;
            }

            base.SpawnFromEntry(spawnPoint, spawnEntry);
        }

        //  3. World Refresh Policy
        protected override bool ShouldSpawnCharactersAfterWorldRefresh(WorldRefreshContext context)
        {
            this.GameConditions = GameConditionController.Instance;

            _hasReconciledWorld = this.GameConditions != null && this.GameConditions.HasValidConfiguration;

            _spawnEvaluationRequested = false;

            return _hasReconciledWorld;
        }

        protected override bool ShouldSpawnEntryAfterWorldRefresh(CharacterAISpawnEntry spawnEntry, WorldRefreshContext context)
        {
            if (spawnEntry is not BossSpawnEntry bossEntry) return false;

            if (context.IsPlayerRespawn && !bossEntry.SpawnWhenPlayerRespawns) return false;

            if (!context.IsPlayerRespawn && !bossEntry.SpawnOnStart) return false;

            return bossEntry.CanSpawn(this.GameConditions);
        }

        //  4. GameCondition Events
        private void HandleConditionStateChanged(GameConditionKey conditionKey, bool value)
        {
            // Defer execution until synchronous condition restoration and world refresh operations have completed.
            _spawnEvaluationRequested = true;
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            this._hasReconciledWorld = false;
            this._spawnEvaluationRequested = false;
        }
        protected override void CacheExternalReferences()
        {
            base.CacheExternalReferences();

            this.GameConditions = GameConditionController.Instance;
        }
        protected override void BindExternalReferences()
        {
            base.BindExternalReferences();

            if (this.GameConditions != null)
            {
                this.GameConditions.ConditionStateChanged += this.HandleConditionStateChanged;
            }
        }
        protected override void UnbindExternalReferences()
        {
            if (this.GameConditions != null)
            {
                this.GameConditions.ConditionStateChanged -= this.HandleConditionStateChanged;
            }

            base.UnbindExternalReferences();
        }
    }
}