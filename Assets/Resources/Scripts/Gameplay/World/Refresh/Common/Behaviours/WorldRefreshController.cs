using System.Linq;
using UnityEngine;

namespace FlameOfTheLost
{
    public class WorldRefreshController : FOTLMonoBehaviour
    {
        // --- Public APIs ---
        // 1. Player Respawn
        public void RefreshForPlayerRespawn()
        {
            this.RefreshForPlayerRespawn(this.ResolveSelectedPlayerSpawnContext());
        }

        public void RefreshForPlayerRespawn(PlayerSpawnPlacementContext spawnContext)
        {
            this.RefreshWorld(new WorldRefreshContext(WorldRefreshReason.PlayerRespawn, spawnContext));
        }

        // 2. Save Reload
        public void RefreshForSaveReload()
        {
            this.RefreshForSaveReload(this.ResolveSelectedPlayerSpawnContext());
        }
        public void RefreshForSaveReload(PlayerSpawnPlacementContext spawnContext)
        {
            this.RefreshWorld(new WorldRefreshContext(WorldRefreshReason.SaveReload, spawnContext));
        }

        // 3. Scene Arrival
        public void RefreshForSceneArrival()
        {
            this.RefreshForSceneArrival(this.ResolveSelectedPlayerSpawnContext());
        }
        public void RefreshForSceneArrival(PlayerSpawnPlacementContext spawnContext)
        {
            this.RefreshWorld(new WorldRefreshContext(WorldRefreshReason.SceneArrival, spawnContext));
        }

        // 4. Initial Scene Entry
        public void RefreshForInitialSceneEntry()
        {
            this.RefreshForInitialSceneEntry(this.ResolveSelectedPlayerSpawnContext());
        }

        public void RefreshForInitialSceneEntry(PlayerSpawnPlacementContext spawnContext)
        {
            this.RefreshWorld(new WorldRefreshContext(WorldRefreshReason.InitialSceneEntry, spawnContext));
        }

        // --- Helpers ---
        // 1. Selected Player Spawn Context
        private PlayerSpawnPlacementContext ResolveSelectedPlayerSpawnContext()
        {
            PlayerSpawnerController playerSpawner = UnityEngine.Object.FindFirstObjectByType<PlayerSpawnerController>();

            if (PlayerSpawnPlacementContext.TryCreateFromSelectedSpawn(playerSpawner, out PlayerSpawnPlacementContext result)) return result;

            Debug.LogWarning($"[{nameof(WorldRefreshController)}] Unable to resolve selected Player spawn context.", this);

            return default;
        }

        // 2. Refresh Dispatch
        private void RefreshWorld(WorldRefreshContext context)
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
