using System;
using System.Collections.Generic;

namespace FlameOfTheLost
{
    [Serializable]
    public class GameSaveData
    {
        // --- Constants ---
        public const int CurrentVersion = 4;

        // --- Data ---
        public int Version = GameSaveData.CurrentVersion;

        //  1. Game Conditions
        public GameConditionSaveData GameCondition = new();

        //  2. Item Container Collections
        public ItemContainerCollectionSaveData ItemContainerCollections = new();

        //  3. Player Spawn
        // Legacy field retained for compatibility.
        public PlayerSpawnSaveData PlayerSpawn = new();

        // Scene-specific spawn records.
        public List<PlayerSceneSpawnSaveEntry> ScenePlayerSpawns = new();

        //  4. Player
        public PlayerSaveData Player = new();

        //  5. World Location
        public PlayerWorldLocationSaveData WorldLocation = new();
    }
}