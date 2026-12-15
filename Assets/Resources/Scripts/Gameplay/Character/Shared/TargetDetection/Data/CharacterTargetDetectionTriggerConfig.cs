using UnityEngine;

namespace FlameOfTheLost
{
    [CreateAssetMenu(fileName = "TgDT_New", menuName = "Data/FlameOfTheLost/Character/Shared/TargetDetection/CharacterTargetDetectionTriggerConfig")]
    public class CharacterTargetDetectionTriggerConfig : CharacterData
    {
        // --- Configs ---
        //  1. Detection
        [Header("Detection")]
        [SerializeField] private CharacterTargetDetectionRangeType _rangeType;
        public CharacterTargetDetectionRangeType RangeType => _rangeType;

        //  2. Collider
        [Header("Collider")]
        [SerializeField] private ColliderConfigurationEntry _colliderConfiguration = new();
        public ColliderConfigurationEntry ColliderConfiguration => _colliderConfiguration;

        // --- Public APIs ---
        public Collider2D ConfigureCollider(GameObject targetGameObject)
        {
            if (targetGameObject == null) return null;

            if (this.ColliderConfiguration == null) return null;

            return this.ColliderConfiguration.ConfigureCollider(targetGameObject, forceTrigger: true);
        }
    }
}