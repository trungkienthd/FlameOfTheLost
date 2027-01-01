using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class CharacterAIDefaultSpawnPointProfile<T> : CharacterAIDefaultSpawnPointProfile
        where T : CharacterAISpawnEntry
    {
        [Header("Configs (CharacterAIDefaultSpawnPointProfile) - Spawn Entries")]
        [SerializeField] private List<T> _characterAISpawnEntries = new();
        public IReadOnlyList<T> CharacterAISpawnEntries => _characterAISpawnEntries;
    }
}