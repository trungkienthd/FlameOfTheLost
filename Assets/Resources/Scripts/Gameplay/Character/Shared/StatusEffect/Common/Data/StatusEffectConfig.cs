using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "SE_Character", menuName = "Data/FlameOfTheLost/Character/Shared/StatusEffect/Character/CharacterStatusEffectConfig")]
    public class StatusEffectConfig : CharacterData
    {
        // --- Initial Status Effects ---
        [Header("Initial Status Effects")]
        [SerializeField] private List<StatusEffectApplicationEntry> _initialStatusEffects = new();
        public IReadOnlyList<StatusEffectApplicationEntry> InitialStatusEffects => _initialStatusEffects;

        // --- Guards ---
        [Header("Guards")]
        [SerializeField] private StatusEffectGuardConfig _statusEffectGuardConfig;
        public StatusEffectGuardConfig GuardConfig => _statusEffectGuardConfig;
    }
}