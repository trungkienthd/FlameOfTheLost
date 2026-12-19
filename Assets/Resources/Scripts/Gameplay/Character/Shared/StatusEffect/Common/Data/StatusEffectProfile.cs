using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "SE_New", menuName = "Data/FlameOfTheLost/Character/Shared/StatusEffect/Common/StatusEffectProfile")]
    public class StatusEffectProfile : ScriptableObject,
        IIdentityProvider,
        IIconProvider
    {
        // --- Data ---
        //  1. Identity
        [Header("Identity")]
        [SerializeField] private int _id;
        [SerializeField] private string _key;
        [SerializeField] private string _displayName;
        [SerializeField, TextArea(5, 5)] private string _description;
        [SerializeField] private Sprite _icon;
        public int Id => _id;
        public string Key => _key;
        public string DisplayName => _displayName;
        public string Description => _description;
        public Sprite Icon => _icon;

        //  2. Classification
        [Header("Classification")]
        [SerializeField] private StatusEffectAffinityType _affinity = StatusEffectAffinityType.Debuff;
        public StatusEffectAffinityType Affinity => _affinity;

        //  3. Lifetime & Stacking
        [Header("Lifetime & Stacking")]
        [SerializeField] private StatusEffectLifetimeType _lifetimeType = StatusEffectLifetimeType.Timed;
        [SerializeField, Min(0.01f)] private float _duration = 5f;
        [SerializeField, Min(1)] private int _maxStacks = 1;
        [SerializeField] private StatusEffectDurationRefreshType _durationRefreshType = StatusEffectDurationRefreshType.Extend;
        public StatusEffectLifetimeType LifetimeType => _lifetimeType;
        public bool IsPersistent => this.LifetimeType == StatusEffectLifetimeType.Persistent;
        public bool IsTimed => this.LifetimeType == StatusEffectLifetimeType.Timed;
        public float Duration => Mathf.Max(0.01f, _duration);
        public int MaxStacks => Mathf.Max(1, _maxStacks);
        public StatusEffectDurationRefreshType DurationRefreshType => _durationRefreshType;

        //  4. Contributions
        //      4.1. Flags
        [Header("Flag")]
        [SerializeField] private List<StatusEffectFlagContributionEntry> _flags = new();
        public IReadOnlyList<StatusEffectFlagContributionEntry> Flags => _flags;

        //      4.2. Stat Modifiers
        [Header("Stat Modifier")]
        [SerializeField] private List<StatusEffectStatModifierContributionEntry> _statModifiers = new();
        public IReadOnlyList<StatusEffectStatModifierContributionEntry> StatModifiers => _statModifiers;

        [SerializeField] private StatusEffectStatModifierCombinationType _combinationType = StatusEffectStatModifierCombinationType.AddStacks;
        public StatusEffectStatModifierCombinationType StatModifierCombinationType => _combinationType;

        //      4.3. Stat Periodics
        [Header("Stat Periodic")]
        [SerializeField] private List<StatusEffectStatPeriodicContributionEntry> _statPeriodics = new();
        public IReadOnlyList<StatusEffectStatPeriodicContributionEntry> StatPeriodics => _statPeriodics;

        //  5. VFX
        [Header("VFX")]
        [SerializeField] private AnimationClip _vfxClip;
        [SerializeField] private int _vfxSortingOrderOffset = 5;
        public AnimationClip VFXClip => _vfxClip;
        public int VFXSortingOrderOffset => _vfxSortingOrderOffset;
    }
}