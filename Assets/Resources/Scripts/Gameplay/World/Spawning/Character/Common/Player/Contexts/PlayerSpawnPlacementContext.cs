using UnityEngine;

namespace FlameOfTheLost
{
    public readonly struct PlayerSpawnPlacementContext
    {
        // --- Properties ---
        public int ProgressionIndex { get; }

        public CharacterRefreshTarget PlayerTarget { get; }

        public bool IsValid { get; }

        // --- Constructor ---
        public PlayerSpawnPlacementContext(int progressionIndex, CharacterRefreshTarget playerTarget)
        {
            this.ProgressionIndex = Mathf.Max(0, progressionIndex);

            this.PlayerTarget = playerTarget;

            this.IsValid = true;
        }

        // --- Factory Methods ---
        // 1. Normal spawning, respawning, and save reloads.
        public static bool TryCreateFromSelectedSpawn(PlayerSpawnerController playerSpawner, out PlayerSpawnPlacementContext result)
        {
            result = default;

            if (playerSpawner == null) return false;
            if (!playerSpawner.TryGetSelectedSpawnLocation( out PlayerResolvedSpawnLocationContext location)) return false;

            if (!location.IsValid) return false;

            result = new PlayerSpawnPlacementContext(location.ProgressionIndex, location.Target);

            return true;
        }

        // 2. MTP and world-boundary arrivals.
        public static bool TryCreateFromArrival(PlayerDefaultSpawnPointProfile associatedProfile, CharacterRefreshTarget actualArrivalTarget, out PlayerSpawnPlacementContext result)
        {
            result = default;

            if (associatedProfile == null) return false;

            result = new PlayerSpawnPlacementContext(associatedProfile.ProgressionIndex, actualArrivalTarget);

            return true;
        }
    }
}
