using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [CreateAssetMenu( fileName = "TgD_New", menuName = "Data/FlameOfTheLost/Character/Shared/TargetDetection/CharacterTargetDetectionConfig")]
    public class CharacterTargetDetectionConfig : CharacterData
    {
        // --- Configs ---
        //  1. Detection Triggers
        [Header("Target Detection Triggers")]
        [SerializeField] private List<CharacterTargetDetectionTriggerConfig> _triggerConfigs = new();
        public IReadOnlyList<CharacterTargetDetectionTriggerConfig> TriggerConfigs => _triggerConfigs;

        //  2. Synchronization
        [Header("Detection Synchronization")]
        [SerializeField, Min(0.05f)] private float _synchronizationInterval = 0.25f;
        public float SynchronizationInterval => _synchronizationInterval;

        // --- Public APIs ---
        //  1. Trigger Configuration Queries
        public bool TryGetTriggerConfig(CharacterTargetDetectionRangeType rangeType, out CharacterTargetDetectionTriggerConfig config)
        {
            config = null;

            if (this.TriggerConfigs == null) return false;

            foreach (CharacterTargetDetectionTriggerConfig candidate in this.TriggerConfigs)
            {
                if (candidate == null) continue;
                if (candidate.RangeType != rangeType) continue;

                // Multiple configurations for the same Range Type are ambiguous and therefore invalid.
                if (config != null)
                {
                    config = null;

                    return false;
                }

                config = candidate;
            }

            return config != null;
        }

        public CharacterTargetDetectionTriggerConfig GetTriggerConfig(CharacterTargetDetectionRangeType rangeType)
        {
            return this.TryGetTriggerConfig(rangeType, out var config)
                ? config
                : null;
        }

        public bool HasTriggerConfig(CharacterTargetDetectionRangeType rangeType)
        {
            return this.TryGetTriggerConfig(rangeType, out _);
        }

        //  2. Validation
        public bool IsValid
        {
            get
            {
                if (this.TriggerConfigs == null) return false;

                if (float.IsNaN(this.SynchronizationInterval) || float.IsInfinity(this.SynchronizationInterval) || this.SynchronizationInterval < 0.05f) return false;

                HashSet<CharacterTargetDetectionRangeType> registeredRangeTypes = new();

                foreach (CharacterTargetDetectionTriggerConfig config in this.TriggerConfigs)
                {
                    if (config == null) return false;

                    if (!System.Enum.IsDefined(typeof(CharacterTargetDetectionRangeType), config.RangeType)) return false;

                    if (!registeredRangeTypes.Add(config.RangeType)) return false;

                    if (config.ColliderConfiguration == null) return false;
                }

                return true;
            }
        }

        // --- Unity Editor ---
//#if UNITY_EDITOR
//        private void OnValidate()
//        {
//            if (!this.IsValid)
//            {
//                Debug.LogWarning($"[{this.name}.{this.GetType().Name}] Invalid Target Detection Config: check range types, duplicate or missing Trigger Configs, Collider Configs and synchronization interval.", this);
//            }
//        }
//#endif
    }
}