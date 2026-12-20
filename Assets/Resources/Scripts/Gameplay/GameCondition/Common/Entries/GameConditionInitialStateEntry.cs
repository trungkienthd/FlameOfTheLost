using System;
using UnityEngine;

namespace FlameOfTheLost
{
    [Serializable]
    public class GameConditionInitialStateEntry
    {
        // --- Data / Configs ---
        [SerializeField] private GameConditionKey _conditionKey = GameConditionKey.None;
        [SerializeField] private bool _initialValue = false;

        [SerializeField] private GameConditionPersistenceType _persistenceType = GameConditionPersistenceType.Persistent;
        public GameConditionKey ConditionKey => _conditionKey;
        public bool InitialValue => _initialValue;
        public GameConditionPersistenceType PersistenceType => _persistenceType;
    }
}