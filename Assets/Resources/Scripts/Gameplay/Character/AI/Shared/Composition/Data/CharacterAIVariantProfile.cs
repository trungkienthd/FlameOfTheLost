using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class CharacterAIVariantProfile : CharacterData
    {
        //   1. Character
        public abstract CharacterAIProfile CharacterProfile { get; }

        //  2. Visual
        [Header("Visual")]
        [SerializeField] private CharacterVisualConfig _visualConfig;
        public CharacterVisualConfig VisualConfig => _visualConfig;
        public CharacterVisualConfig ResolvedVisualConfig => this.VisualConfig != null
            ? this.VisualConfig
            : (this.CharacterProfile != null ? this.CharacterProfile.DefaultVisualConfig : null);

        //  3. Target Detection
        [Header("Target Detection")]
        [SerializeField] private CharacterTargetDetectionConfig _targetDetectionConfig;
        public CharacterTargetDetectionConfig TargetDetectionConfig => _targetDetectionConfig;
        public CharacterTargetDetectionConfig ResolvedTargetDetectionConfig => this.TargetDetectionConfig != null
            ? this.TargetDetectionConfig
            : (this.CharacterProfile != null ? this.CharacterProfile.TargetDetectionConfig : null);

        //  4. Initial Inventory
        [Header("Initial Inventory")]
        [SerializeField] private List<InventoryItemEntry> _initialInventoryEntries = new();
        public IReadOnlyList<InventoryItemEntry> InitialInventoryEntries => _initialInventoryEntries;

        //  5. Initial Character-Learned Special Skills
        [Header("Initial Character-Learned Special Skills")]
        [SerializeField] private List<SkillProfile> _initialLearnedSpecialSkills = new();
        public IReadOnlyList<SkillProfile> InitialLearnedSpecialSkills => _initialLearnedSpecialSkills;

        // --- Validation ---
        public virtual bool IsValid => this.CharacterProfile != null;
    }
}