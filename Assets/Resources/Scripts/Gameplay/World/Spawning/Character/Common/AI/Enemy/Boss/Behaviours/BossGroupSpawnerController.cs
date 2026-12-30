using System.Collections.Generic;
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

        private readonly HashSet<BossSpawnEntry> _pendingSpawnEntries = new();

        // --- Unity Callbacks ---
        private void LateUpdate()
        {
            if (!_hasReconciledWorld) return;

            if (_pendingSpawnEntries.Count == 0) return;

            HashSet<BossSpawnEntry> pendingEntries = new(_pendingSpawnEntries);

            _pendingSpawnEntries.Clear();

            this.SpawnCharacters(spawnEntry => spawnEntry is BossSpawnEntry bossEntry && pendingEntries.Contains(bossEntry));
        }

        // --- Helpers ---
        //  1. Entry Spawning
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

        //  2. World Refresh Policy
        protected override bool ShouldSpawnCharactersAfterWorldRefresh(WorldRefreshContext context)
        {
            this.GameConditions = GameConditionController.Instance;

            _hasReconciledWorld = this.GameConditions != null && this.GameConditions.HasValidConfiguration;

            _pendingSpawnEntries.Clear();

            return _hasReconciledWorld;
        }

        protected override bool ShouldSpawnEntryAfterWorldRefresh(CharacterAISpawnEntry spawnEntry, WorldRefreshContext context)
        {
            if (spawnEntry is not BossSpawnEntry bossEntry) return false;

            if (context.IsPlayerRespawn && !bossEntry.SpawnWhenPlayerRespawns) return false;

            if (!context.IsPlayerRespawn && !bossEntry.SpawnOnStart) return false;

            return bossEntry.CanSpawn(this.GameConditions);
        }

        //  3. GameCondition Events
        private void HandleConditionStateChanged(GameConditionKey conditionKey, bool value)
        {
            if (!_hasReconciledWorld) return;

            if (this.EnemyDefaultSpawnPointControllers == null) return;

            foreach (var spawnPoint in this.EnemyDefaultSpawnPointControllers)
            {
                if (spawnPoint == null) continue;

                foreach (var spawnEntry in this.GetSpawnEntries(spawnPoint))
                {
                    if (spawnEntry is not BossSpawnEntry bossEntry) continue;

                    if (!bossEntry.IsAffectedByCondition(conditionKey)) continue;

                    _pendingSpawnEntries.Add(bossEntry);
                }
            }
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            _hasReconciledWorld = false;
            _pendingSpawnEntries.Clear();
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