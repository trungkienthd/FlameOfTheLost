using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FlameOfTheLost
{
    public class WorldRefreshController : FOTLMonoBehaviour
    {
        // --- Public APIs ---
        //  1. Player Respawn
        public void RefreshForPlayerRespawn()
        {
            this.RefreshForPlayerRespawn(this.ResolveSelectedPlayerSpawnContext());
        }

        public void RefreshForPlayerRespawn(PlayerSpawnPlacementContext spawnContext)
        {
            var context = new WorldRefreshContext(WorldRefreshReason.PlayerRespawn, spawnContext);
            this.RefreshWorld(context);
        }

        //  2. Save Reload
        public void RefreshForSaveReload()
        {
            this.RefreshForSaveReload(this.ResolveSelectedPlayerSpawnContext());
        }

        public void RefreshForSaveReload(PlayerSpawnPlacementContext spawnContext)
        {
            var context = new WorldRefreshContext(WorldRefreshReason.SaveReload, spawnContext);
            this.RefreshWorld(context);
        }

        //  3. Scene Arrival
        public void RefreshForSceneArrival()
        {
            this.RefreshForSceneArrival(this.ResolveSelectedPlayerSpawnContext());
        }

        public void RefreshForSceneArrival(PlayerSpawnPlacementContext spawnContext)
        {
            var context = new WorldRefreshContext(WorldRefreshReason.SceneArrival, spawnContext);
            this.RefreshWorld(context);
        }

        //  4. Initial Scene Entry
        public void RefreshForInitialSceneEntry()
        {
            this.RefreshForInitialSceneEntry(this.ResolveSelectedPlayerSpawnContext());
        }

        public void RefreshForInitialSceneEntry(PlayerSpawnPlacementContext spawnContext)
        {
            var context = new WorldRefreshContext(WorldRefreshReason.InitialSceneEntry, spawnContext);
            this.RefreshWorld(context);
        }

        // --- Helpers ---
        //  1. Selected Player Spawn Context
        private PlayerSpawnPlacementContext ResolveSelectedPlayerSpawnContext()
        {
            PlayerSpawnerController playerSpawner = UnityEngine.Object.FindFirstObjectByType<PlayerSpawnerController>();

            if (PlayerSpawnPlacementContext.TryCreateFromSelectedSpawn(playerSpawner, out PlayerSpawnPlacementContext result)) return result;

            Debug.LogWarning($"[{this.gameObject.name}.{nameof(WorldRefreshController)}] Unable to resolve selected Player spawn context.", this);
            return default;
        }

        //  2. Refresh Coordination
        private void RefreshWorld(WorldRefreshContext context)
        {
            GameConditionController gameConditions = GameConditionController.Instance;

            // Save Reload and Scene Arrival restore conditions through GameSaveController before reaching this method.
            bool resetTransientConditions = context.IsPlayerRespawn;

            bool shouldRebindGameplayReferences = false;

            if (resetTransientConditions)
            {
                if (gameConditions == null)
                {
                    Debug.LogError($"[{this.gameObject.name}.{nameof(WorldRefreshController)}] Cannot reset Transient Game Conditions because {nameof(GameConditionController)} is missing.", this);
                }
                else
                {
                    // Suspend gameplay observations while conditions and world content are being refreshed.
                    gameConditions.UnbindGameplayReferences();

                    shouldRebindGameplayReferences = true;
                }
            }

            try
            {
                // Reset before any refreshed world content evaluates Game Condition states.
                if (shouldRebindGameplayReferences)
                {
                    string currentSceneName = SceneManager.GetActiveScene().name;

                    gameConditions.ResetTransientConditionsForScene(currentSceneName);
                }

                this.DispatchWorldRefresh(context);
            }
            finally
            {
                // Recalculate gameplay-derived conditions and bind observers to the newly refreshed world content.
                if (shouldRebindGameplayReferences && gameConditions != null)
                {
                    if (!gameConditions.BindGameplayReferences())
                    {
                        Debug.LogError($"[{this.gameObject.name}.{nameof(WorldRefreshController)}] Failed to rebind Game Condition gameplay references after Player Respawn.", this);
                    }
                }
            }
        }

        //  3. Refresh Dispatch
        private void DispatchWorldRefresh(WorldRefreshContext context)
        {
            MonoBehaviour[] behaviours = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            IWorldRefreshable[] refreshables = behaviours
                .OfType<IWorldRefreshable>()
                .OrderBy(refreshable => refreshable.WorldRefreshPriority)
                .ToArray();

            for (int i = 0; i < refreshables.Length; i++)
            {
                refreshables[i].RefreshWorldContent(context);
            }
        }
    }
}