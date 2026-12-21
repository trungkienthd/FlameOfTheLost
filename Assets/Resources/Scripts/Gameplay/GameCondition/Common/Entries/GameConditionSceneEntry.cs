using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [Serializable]
    public sealed class GameConditionSceneEntry
    {
        // --- Data / Configs ---
        //  1. Scene
        [SerializeField] private string _sceneName;
        public string SceneName => _sceneName;

        //  2. Initial Condition States
        [SerializeField]
        private List<GameConditionInitialStateEntry> _initialStateEntries = new(); public IReadOnlyList<GameConditionInitialStateEntry> InitialStateEntries => _initialStateEntries;
    }
}