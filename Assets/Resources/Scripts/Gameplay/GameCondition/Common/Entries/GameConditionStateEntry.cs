using System;
using UnityEngine;

namespace FlameOfTheLost
{
    [Serializable]
    public class GameConditionStateEntry
    {
        // --- Data ---
        [SerializeField] private GameConditionKey _conditionKey;
        [SerializeField] private GameConditionPersistenceType _persistenceType;
        public GameConditionKey ConditionKey
        {
            get => _conditionKey;
            private set => _conditionKey = value;
        }
        public GameConditionPersistenceType PersistenceType
        {
            get => _persistenceType;
            private set => _persistenceType = value;
        }

        [SerializeField] private bool _value;
        public bool Value
        {
            get => _value;
            set => _value = value;
        }

        // --- Constructor ---
        public GameConditionStateEntry(GameConditionKey conditionKey, bool value, GameConditionPersistenceType persistenceType = GameConditionPersistenceType.Persistent)
        {
            this.ConditionKey = conditionKey;
            this.Value = value;
            this.PersistenceType = persistenceType;
        }
    }
}