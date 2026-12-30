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

        private readonly Dictionary<CharacterRootController, BossSpawnEntry> _bossEntriesByCharacter = new();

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

        protected override void NotifyCharacterAISpawned(CharacterAIDefaultSpawnPointController spawnPoint, CharacterAISpawnEntry spawnEntry, CharacterRootController character)
        {
            if (spawnEntry is BossSpawnEntry bossEntry && character is BossRootController boss)
            {
                if (boss.DeathHandler == null)
                {
                    Debug.LogError($"[{boss.name}.{this.GetType().Name}] Missing {nameof(CharacterDeathHandler)}.", boss);
                }
                else if (!_bossEntriesByCharacter.ContainsKey(boss))
                {
                    _bossEntriesByCharacter.Add(boss, bossEntry);

                    boss.DeathHandler.OnTechnicalDeath += this.HandleBossTechnicalDeath;
                }
            }

            base.NotifyCharacterAISpawned(spawnPoint, spawnEntry, character);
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

        //  4. Death Events
        private void HandleBossTechnicalDeath(CharacterDeathContext context)
        {
            CharacterRootController boss = context.Character;

            if (boss == null || !boss.IsDead) return;

            if (!_bossEntriesByCharacter.TryGetValue(boss, out BossSpawnEntry bossEntry)) return;

            GameConditionController gameConditions = GameConditionController.Instance;

            if (gameConditions == null || !gameConditions.HasValidConfiguration)
            {
                Debug.LogError($"[{boss.name}.{this.GetType().Name}] Cannot record boss defeat. GameCondition configuration is unavailable.", this);
                return;
            }

            gameConditions.SatisfyCondition(bossEntry.DefeatConditionKey);
        }

        //  5. Subscription cleanup
        private void ClearBossDeathSubscriptions()
        {
            foreach (var pair in _bossEntriesByCharacter)
            {
                CharacterRootController boss = pair.Key;

                if (boss == null || boss.DeathHandler == null) continue;

                boss.DeathHandler.OnTechnicalDeath -= this.HandleBossTechnicalDeath;
            }

            _bossEntriesByCharacter.Clear();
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

            this.SpawnedCharactersClearing += this.ClearBossDeathSubscriptions;
        }
        protected override void UnbindExternalReferences()
        {
            this.SpawnedCharactersClearing -= this.ClearBossDeathSubscriptions;

            this.ClearBossDeathSubscriptions();

            if (this.GameConditions != null)
            {
                this.GameConditions.ConditionStateChanged -= this.HandleConditionStateChanged;
            }

            base.UnbindExternalReferences();
        }
    }
}