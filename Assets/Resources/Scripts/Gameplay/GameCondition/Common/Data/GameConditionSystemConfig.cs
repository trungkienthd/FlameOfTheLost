using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "GameCdt_New", menuName = "Data/FlameOfTheLost/GameCondition/GameConditionSystemConfig")]
    public sealed class GameConditionSystemConfig : FOTLData
    {
        // --- Data / Configs ---
        //  1. Global Initial Condition States
        [Header("Global Initial Condition States")]
        [SerializeField] private List<GameConditionInitialStateEntry> _initialStateEntries = new();
        public IReadOnlyList<GameConditionInitialStateEntry> InitialStateEntries => _initialStateEntries;

        //  2. Scene Configurations
        [Header("Scene Configurations")]
        [SerializeField]
        private List<GameConditionSceneEntry> _sceneConfigs = new();
        public IReadOnlyList<GameConditionSceneEntry> SceneConfigs => _sceneConfigs;

        //  3. Tutorial Progress
        [Header("Tutorial Progress")]
        [SerializeField] private string _tutorialSceneName = "GreenvaleBorderPath";
        [SerializeField, Min(1)] private int _firstEnemyDefaultSpawnPointId = 22001;
        public string TutorialSceneName => _tutorialSceneName;
        public int FirstEnemyDefaultSpawnPointId => _firstEnemyDefaultSpawnPointId;
    }
}