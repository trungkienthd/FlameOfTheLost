
using UnityEngine;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "AtkDdg_New", menuName = "Data/FlameOfTheLost/Character/AI/Shared/Dodge/AttackDodgeConfig")]
    public class CharacterAIAttackDodgeConfig : CharacterData
    {
        // --- Observation ---
        [Header("Attack Observation")]
        [SerializeField, Min(1)] private int _maximumObservedTargets = 1;
        [SerializeField, Min(0.1f)] private float _observationDistance = 2.8f;
        [SerializeField, Min(0.1f)] private float _threatDistance = 1.8f;
        [SerializeField, Range(-1f, 1f)] private float _minimumFacingDot = 0.35f;
        public int MaximumObservedTargets => Mathf.Max(1, _maximumObservedTargets);
        public float ObservationDistance => _observationDistance;
        public float ThreatDistance => _threatDistance;
        public float MinimumFacingDot => _minimumFacingDot;

        // --- Recognition ---
        [Header("Attack Recognition")]
        [SerializeField, Range(0f, 1f)] private float _recognitionChance = 0.6f;
        [SerializeField, Min(0f)] private float _minimumReactionDelay = 0.12f;
        [SerializeField, Min(0f)] private float _maximumReactionDelay = 0.28f;
        public float RecognitionChance => _recognitionChance;
        public float MinimumReactionDelay => _minimumReactionDelay;
        public float MaximumReactionDelay => Mathf.Max(_minimumReactionDelay, _maximumReactionDelay);

        // --- Timing ---
        [Header("Timing Accuracy")]
        [SerializeField, Min(0f)] private float _maximumTimingError = 0.1f;
        [SerializeField, Min(0f)] private float _desiredDodgeLeadTime = 0.05f;
        [SerializeField, Min(0f)] private float _lateReactionTolerance = 0.1f;
        public float MaximumTimingError => _maximumTimingError;
        public float DesiredDodgeLeadTime => _desiredDodgeLeadTime;
        public float LateReactionTolerance => _lateReactionTolerance;

        // --- Dodge Availability ---
        [Header("Dodge Availability")]
        [SerializeField, Min(0f)] private float _dodgeCooldown = 4f;
        public float DodgeCooldown => _dodgeCooldown;

        // --- Direction / Safety ---
        [Header("Dodge Safety")]
        [SerializeField] private LayerMask _obstacleLayers;
        [SerializeField, Min(0.05f)] private float _safetyRadius = 0.3f;
        public LayerMask ObstacleLayers => _obstacleLayers;
        public float SafetyRadius => _safetyRadius;

#if UNITY_EDITOR
        private void OnValidate()
        {
            _maximumObservedTargets = Mathf.Max(1, _maximumObservedTargets);

            _observationDistance = Mathf.Max(0.1f, _observationDistance);

            _threatDistance = Mathf.Clamp(_threatDistance, 0.1f, _observationDistance);

            _minimumReactionDelay = Mathf.Max(0f, _minimumReactionDelay);
            _maximumReactionDelay = Mathf.Max(_minimumReactionDelay, _maximumReactionDelay);

            _maximumTimingError = Mathf.Max(0f, _maximumTimingError);

            _desiredDodgeLeadTime = Mathf.Max(0f, _desiredDodgeLeadTime);

            _lateReactionTolerance = Mathf.Max(0f, _lateReactionTolerance);

            _dodgeCooldown = Mathf.Max(0f, _dodgeCooldown);

            _safetyRadius = Mathf.Max(0.05f, _safetyRadius);
        }
#endif
    }
}
