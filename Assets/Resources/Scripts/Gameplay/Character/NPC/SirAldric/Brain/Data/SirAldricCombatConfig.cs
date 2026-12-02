
using UnityEngine;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "SirAldricCombatConfig", menuName = "Data/FlameOfTheLost/Character/NPC/SirAldric/CombatConfig")]
    public class SirAldricCombatConfig : CharacterData
    {
        // --- Skills ---
        [Header("Skills")]
        [SerializeField] private MeleeSkillProfile _oathboundStrike;
        [SerializeField] private MeleeSkillProfile _guardiansResolve;
        [SerializeField] private AttackSide _attackSide = AttackSide.Left;
        public MeleeSkillProfile OathboundStrike => _oathboundStrike;
        public MeleeSkillProfile GuardiansResolve => _guardiansResolve;
        public AttackSide AttackSide => _attackSide;

        // --- Engagement ---
        [Header("Engagement")]
        [SerializeField, Min(0.1f)] private float _detectionRadius = 5f;
        [SerializeField, Min(0.1f)] private float _maximumDistanceFromPlayer = 7f;
        [SerializeField] private LayerMask _targetLayers;
        public float DetectionRadius => _detectionRadius;
        public float MaximumDistanceFromPlayer => _maximumDistanceFromPlayer;
        public LayerMask TargetLayers => _targetLayers;

        // --- Positioning ---
        [Header("Combat Positioning")]
        [SerializeField, Min(0.1f)] private float _preferredCombatDistance = 1.15f;
        [SerializeField, Min(0.1f)] private float _normalAttackRange = 1.45f;
        [SerializeField, Min(0.1f)] private float _heavyAttackRange = 1.8f;
        [SerializeField, Min(0.1f)] private float _guardianRange = 1.6f;
        [SerializeField, Min(0.1f)] private float _chaseSpeedMultiplier = 1f;
        public float PreferredCombatDistance => _preferredCombatDistance;
        public float NormalAttackRange => _normalAttackRange;
        public float HeavyAttackRange => _heavyAttackRange;
        public float GuardianRange => _guardianRange;
        public float ChaseSpeedMultiplier => _chaseSpeedMultiplier;

        // --- Combat Timing ---
        [Header("Combat Timing")]
        [SerializeField, Min(0.05f)] private float _decisionInterval = 0.35f;
        [SerializeField, Min(0f)] private float _normalRecoveryDuration = 0.35f;
        [SerializeField, Min(0f)] private float _specialRecoveryDuration = 0.65f;
        public float DecisionInterval => _decisionInterval;
        public float NormalRecoveryDuration => _normalRecoveryDuration;
        public float SpecialRecoveryDuration => _specialRecoveryDuration;

        // --- Offensive Special ---
        [Header("Oathbound Strike")]
        [SerializeField, Min(0f)] private float _heavyReuseDelay = 3f;
        [SerializeField, Range(0f, 1f)] private float _heavyAttackChance = 0.35f;
        public float HeavyReuseDelay => _heavyReuseDelay;
        public float HeavyAttackChance => _heavyAttackChance;

        // --- Defensive Special ---
        [Header("Guardian's Resolve")]
        [SerializeField, Min(0f)] private float _guardianReuseDelay = 7f;
        [SerializeField, Range(0f, 1f)] private float _guardianHealthThreshold = 0.45f;
        [SerializeField, Min(1)] private int _guardianEnemyCount = 2;
        [SerializeField, Min(0.1f)] private float _playerProtectionRadius = 2f;
        public float GuardianReuseDelay => _guardianReuseDelay;
        public float GuardianHealthThreshold => _guardianHealthThreshold;
        public int GuardianEnemyCount => _guardianEnemyCount;
        public float PlayerProtectionRadius => _playerProtectionRadius;

        // --- Dodge ---
        [Header("Dodge")]
        [SerializeField, Range(0f, 1f)] private float _dodgeHealthThreshold = 0.35f;
        [SerializeField, Min(0f)] private float _dodgeCooldown = 4f;
        [SerializeField, Min(0.1f)] private float _dodgeThreatDistance = 1.5f;
        [SerializeField] private LayerMask _dodgeObstacleLayers;
        [SerializeField, Min(0.05f)] private float _dodgeSafetyRadius = 0.3f;
        public float DodgeHealthThreshold => _dodgeHealthThreshold;
        public float DodgeCooldown => _dodgeCooldown;
        public float DodgeThreatDistance => _dodgeThreatDistance;
        public LayerMask DodgeObstacleLayers => _dodgeObstacleLayers;
        public float DodgeSafetyRadius => _dodgeSafetyRadius;


        // --- Intelligent Dodge ---
        [Header("Intelligent Dodge")]
        [SerializeField] private CharacterAIAttackDodgeConfig _attackDodgeConfig;
        public CharacterAIAttackDodgeConfig AttackDodgeConfig => _attackDodgeConfig;


#if UNITY_EDITOR
        private void OnValidate()
        {
            _detectionRadius = Mathf.Max(0.1f, this.DetectionRadius);
            _maximumDistanceFromPlayer = Mathf.Max(0.1f, this.MaximumDistanceFromPlayer);

            _preferredCombatDistance = Mathf.Max(0.1f, this.PreferredCombatDistance);

            _normalAttackRange = Mathf.Max(0.1f, this.NormalAttackRange);
            _heavyAttackRange = Mathf.Max(0.1f, this.HeavyAttackRange);

            _guardianRange = Mathf.Max(0.1f, this.GuardianRange);
            _chaseSpeedMultiplier = Mathf.Max(0.1f, this.ChaseSpeedMultiplier);

            _decisionInterval = Mathf.Max(0.05f, this.DecisionInterval);

            _guardianEnemyCount = Mathf.Max(1, this.GuardianEnemyCount);
            _playerProtectionRadius = Mathf.Max(0.1f, this.PlayerProtectionRadius);

            _dodgeThreatDistance = Mathf.Max(0.1f, this.DodgeThreatDistance);
            _dodgeSafetyRadius = Mathf.Max(0.05f, this.DodgeSafetyRadius);
        }
#endif
    }
}
