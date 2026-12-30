using UnityEngine;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "Brn_Chr_AI_Enemy_Boss_GorVakh", menuName = "Data/FlameOfTheLost/Character/AI/Enemy/Boss/GorVakh/BrainConfig")]
    public sealed class GorVakhBrainConfig : CharacterData
    {
        // --- Skills ---
        [Header("Skills")]
        [SerializeField] private AreaSkillProfile _seismicRupture;
        [SerializeField] private SelfSkillProfile _warlordsFury;
        [SerializeField] private AttackSide _attackSide = AttackSide.Left;
        public AreaSkillProfile SeismicRupture => _seismicRupture;
        public SelfSkillProfile WarlordsFury => _warlordsFury;
        public AttackSide AttackSide => _attackSide;

        // --- Engagement ---
        [Header("Engagement")]
        [SerializeField, Min(0f)] private float _targetSwitchAdvantage = 0.75f;
        [SerializeField, Min(0.1f)] private float _preferredCombatDistance = 1.2f;
        [SerializeField, Min(0f)] private float _chaseSpeedMultiplier = 1f;
        [SerializeField, Min(0.01f)] private float _decisionInterval = 0.2f;
        public float TargetSwitchAdvantage => _targetSwitchAdvantage;
        public float PreferredCombatDistance => _preferredCombatDistance;
        public float ChaseSpeedMultiplier => _chaseSpeedMultiplier;
        public float DecisionInterval => _decisionInterval;

        // --- Attack Ranges ---
        [Header("Attack Ranges")]
        [SerializeField, Min(0.1f)] private float _normalAttackRange = 1.6f;
        [SerializeField, Min(0.1f)] private float _innateSpecialRange = 1.9f;
        [SerializeField, Min(0.1f)] private float _seismicRuptureRange = 4f;
        [SerializeField, Min(0.1f)] private float _nearbyOpponentRadius = 3f;
        public float NormalAttackRange => _normalAttackRange;
        public float InnateSpecialRange => _innateSpecialRange;
        public float SeismicRuptureRange => _seismicRuptureRange;
        public float NearbyOpponentRadius => _nearbyOpponentRadius;

        // --- Combo ---
        [Header("Combo")]
        [SerializeField, Min(0f)] private float _comboAttackInterval = 0.2f;
        [SerializeField, Min(0.1f)] private float _minimumRecoveryDuration = 1.3f;
        [SerializeField, Min(0.1f)] private float _maximumRecoveryDuration = 1.8f;
        [SerializeField, Range(0f, 1f)] private float _longComboChance = 0.45f;
        [SerializeField, Range(0f, 1f)] private float _earthbreakerComboChance = 0.7f;
        public float ComboAttackInterval => _comboAttackInterval;
        public float MinimumRecoveryDuration => _minimumRecoveryDuration;
        public float MaximumRecoveryDuration => Mathf.Max(this.MinimumRecoveryDuration, _maximumRecoveryDuration);
        public float LongComboChance => _longComboChance;
        public float EarthbreakerComboChance => _earthbreakerComboChance;

        // --- Special Skill Policies ---
        [Header("Special Skill Policies")]
        [SerializeField, Min(0f)] private float _innateSpecialReuseDelay = 3f;
        [SerializeField, Min(0f)] private float _seismicRuptureReuseDelay = 6f;
        [SerializeField, Min(0f)] private float _warlordsFuryReuseDelay = 22f;
        [SerializeField, Range(0f, 1f)] private float _warlordsFuryHPThreshold = 0.65f;
        [SerializeField, Min(1)] private int _earthbreakerMinimumOpponentCount = 2;
        public float InnateSpecialReuseDelay => _innateSpecialReuseDelay;
        public float SeismicRuptureReuseDelay => _seismicRuptureReuseDelay;
        public float WarlordsFuryReuseDelay => _warlordsFuryReuseDelay;
        public float WarlordsFuryHPThreshold => _warlordsFuryHPThreshold;
        public int EarthbreakerMinimumOpponentCount => _earthbreakerMinimumOpponentCount;

        // --- Intelligent Dodge ---
        [Header("Intelligent Dodge")]
        [SerializeField] private CharacterAIAttackDodgeConfig _attackDodgeConfig;
        public CharacterAIAttackDodgeConfig AttackDodgeConfig => _attackDodgeConfig;

#if UNITY_EDITOR
        private void OnValidate()
        {
            _preferredCombatDistance = Mathf.Min(_preferredCombatDistance, this.NormalAttackRange);

            _maximumRecoveryDuration = Mathf.Max(this.MinimumRecoveryDuration, _maximumRecoveryDuration);

            _seismicRuptureRange = Mathf.Max(this.NormalAttackRange, _seismicRuptureRange);
        }
#endif
    }
}