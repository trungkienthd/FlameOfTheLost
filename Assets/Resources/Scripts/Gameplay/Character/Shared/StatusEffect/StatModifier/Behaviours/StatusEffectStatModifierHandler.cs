using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public class StatusEffectStatModifierHandler : StatusEffectContributionHandlerBase
    {
        // --- References ---
        private List<IStatusEffectStatModifierMultiplierConsumer> _multiplierConsumers = new();
        private List<IStatusEffectStatModifierAdditiveConsumer> _additiveConsumers = new();
        private IVirtualHPGrantedConsumer _virtualHPConsumer;
        private List<IStatusEffectStatModifierMultiplierConsumer> MultiplierConsumers
        {
            get => _multiplierConsumers;
            set => _multiplierConsumers = value;
        }
        private List<IStatusEffectStatModifierAdditiveConsumer> AdditiveConsumers
        {
            get => _additiveConsumers;
            set => _additiveConsumers = value;
        }
        private IVirtualHPGrantedConsumer VirtualHPGrantedConsumer
        {
            get => _virtualHPConsumer;
            set => _virtualHPConsumer = value;
        }

        // --- Runtime ---
        [Header("Runtime - SE Modifier Aggregate Map")]
        [SerializeField] private StatusEffectStatModifierTargetToAccumulatorDictionary _modifierAggregateMap = new();

        // --- Data ---
        // Preserve the supported target distribution order.
        private static readonly StatusEffectStatModifierTarget[] DistributionOrder =
        {
            StatusEffectStatModifierTarget.MovementSpeedScale,

            StatusEffectStatModifierTarget.DamageDealt,
            StatusEffectStatModifierTarget.KnockbackDealt,

            StatusEffectStatModifierTarget.DamageReceived,
            StatusEffectStatModifierTarget.KnockbackReceived,

            StatusEffectStatModifierTarget.VirtualHPGranted,

            StatusEffectStatModifierTarget.FPCost,
            StatusEffectStatModifierTarget.StaminaCost,

            StatusEffectStatModifierTarget.StaminaRegenRate,
            StatusEffectStatModifierTarget.StaminaRegenDelayDelta,
        };

        // --- Public APIs ---
        public override void Recompute()
        {
            if (!this.IsBound) return;

            this.ClearAggregateMap();

            // Group contributions by Target and Operation.
            var buckets = new Dictionary<(StatusEffectStatModifierTarget target, StatusEffectStatModifierOperationType operation), RuntimeStatusEffectStatModifierBucketState>();

            foreach (var effect in this.RuntimeStatusEffects)
            {
                if (!StatusEffectStatModifierHandler.IsActive(effect)) continue;

                var modifiers = effect.RuntimeScaledStatModifiers;
                if (modifiers == null) continue;

                var combinationType = effect.Profile.StatModifierCombinationType;

                foreach (var modifier in modifiers)
                {
                    if (modifier == null) continue;

                    if (!StatusEffectStatModifierUtility.ValidateOperation(modifier.Target, modifier.Operation)) continue;

                    if (float.IsNaN(modifier.Value) || float.IsInfinity(modifier.Value)) continue;

                    // Prevent negative individual multipliers.
                    float value = modifier.Operation == StatusEffectStatModifierOperationType.Multiply
                        ? Mathf.Max(0f, modifier.Value)
                        : modifier.Value;

                    var key = (modifier.Target, modifier.Operation);

                    if (!buckets.TryGetValue(key, out var state))
                    {
                        state = new RuntimeStatusEffectStatModifierBucketState
                        {
                            StackedValue = modifier.Operation == StatusEffectStatModifierOperationType.Multiply
                                ? 1f
                                : 0f,
                            HasAbsoluteOverridden = false,
                            AbsoluteOverriddenValue = 0f,
                        };
                    }

                    switch (combinationType)
                    {
                        default:
                        case StatusEffectStatModifierCombinationType.AddStacks:
                            {
                                if (modifier.Operation == StatusEffectStatModifierOperationType.Multiply)
                                {
                                    state.StackedValue *= value;
                                }
                                else if (modifier.Operation == StatusEffectStatModifierOperationType.AddFlat)
                                {
                                    state.StackedValue += value;
                                }

                                break;
                            }

                        case StatusEffectStatModifierCombinationType.AbsoluteOverride:
                            {
                                state.HasAbsoluteOverridden = true;

                                state.AbsoluteOverriddenValue = value;

                                break;
                            }
                    }

                    buckets[key] = state;
                }
            }

            // Finalize combination buckets into the aggregate map.
            foreach (var bucket in buckets)
            {
                var (target, operation) = bucket.Key;

                var state = bucket.Value;

                float combinedValue = state.HasAbsoluteOverridden
                    ? state.AbsoluteOverriddenValue
                    : state.StackedValue;

                this.Accumulate(target, operation, combinedValue);
            }

            this.ApplyAllAggregates();
        }

        public override void ClearAndApply()
        {
            this.ClearAggregateMap();

            this.ApplyAllAggregates();
        }

        // --- Helpers ---
        // 1. Consumer Registration
        protected override void RegisterConsumers()
        {
            this.MultiplierConsumers    = new List<IStatusEffectStatModifierMultiplierConsumer>();
            this.AdditiveConsumers      = new List<IStatusEffectStatModifierAdditiveConsumer>();

            this.VirtualHPGrantedConsumer = null;

            if (this.StatusEffectController == null) return;

            var behaviours = this.StatusEffectController.GetStatusEffectConsumerBehaviours();

            foreach (var behaviour in behaviours)
            {
                if (behaviour is IStatusEffectStatModifierMultiplierConsumer multiplierConsumer)
                {
                    this.MultiplierConsumers.Add(multiplierConsumer);
                }
                if (behaviour is IStatusEffectStatModifierAdditiveConsumer additiveConsumer)
                {
                    this.AdditiveConsumers.Add(additiveConsumer);
                }

                if (behaviour is IVirtualHPGrantedConsumer virtualHPConsumer)
                {
                    this.VirtualHPGrantedConsumer = virtualHPConsumer;
                }
            }
        }

        // 2. Aggregate Map Management
        private void ClearAggregateMap()
        {
            _modifierAggregateMap.Clear();
        }

        private void Accumulate(StatusEffectStatModifierTarget target, StatusEffectStatModifierOperationType operation, float value)
        {
            if (!_modifierAggregateMap.TryGetValue(target, out var channel))
            {
                channel = new RuntimeStatusEffectStatModifierAccumulator();

                _modifierAggregateMap[target] = channel;
            }

            if (operation == StatusEffectStatModifierOperationType.Multiply)
            {
                channel.TotalMultiplier *= Mathf.Max(0f, value);
            }
            else if (operation == StatusEffectStatModifierOperationType.AddFlat)
            {
                channel.TotalAdditiveFlat += value;
            }
        }

        // 3. Consumer Distribution
        private void ApplyAllAggregates()
        {
            foreach (var target in DistributionOrder)
            {
                // Virtual HP channel.
                if (target == StatusEffectStatModifierTarget.VirtualHPGranted)
                {
                    int granted = Mathf.Max(0, Mathf.RoundToInt(this.GetAdditiveFlat(target)));

                    this.VirtualHPGrantedConsumer?.SetVirtualHPGranted(granted);

                    continue;
                }

                // Multiplier channel.
                if (StatusEffectStatModifierUtility.ValidateOperation(target, StatusEffectStatModifierOperationType.Multiply))
                {
                    float multiplier = this.ClampMultiplier(target, this.GetMultiplier(target));

                    foreach (var consumer in this.MultiplierConsumers)
                    {
                        consumer?.SetStatusEffectStatModifierMultiplier(target, multiplier);
                    }
                }

                // Additive channel.
                if (StatusEffectStatModifierUtility.ValidateOperation(target, StatusEffectStatModifierOperationType.AddFlat))
                {
                    float additive = this.ClampAddFlat(target, this.GetAdditiveFlat(target));

                    foreach (var consumer in this.AdditiveConsumers)
                    {
                        consumer?.SetStatusEffectStatModifierAdditiveFlat(target, additive);
                    }
                }
            }
        }

        // 4. Aggregate Queries
        private float GetMultiplier(StatusEffectStatModifierTarget target)
        {
            if (!StatusEffectStatModifierUtility.ValidateOperation(target, StatusEffectStatModifierOperationType.Multiply))
            {
                Debug.LogWarning($"[{this.BrainBehaviour.CharacterName}.{nameof(StatusEffectStatModifierHandler)}] Target {target} does not support Multiply.", this);
                return 1f;
            }

            return _modifierAggregateMap.TryGetValue(target, out var channel)
                ? channel.TotalMultiplier
                : 1f;
        }
        private float GetAdditiveFlat(StatusEffectStatModifierTarget target)
        {
            if (!StatusEffectStatModifierUtility.ValidateOperation(target, StatusEffectStatModifierOperationType.AddFlat))
            {
                Debug.LogWarning($"[{this.BrainBehaviour.CharacterName}.{nameof(StatusEffectStatModifierHandler)}] Target {target} does not support AddFlat.", this);
                return 0f;
            }

            return _modifierAggregateMap.TryGetValue(target, out var channel)
                ? channel.TotalAdditiveFlat
                : 0f;
        }

        // 5. Guard Configuration
        private float ClampMultiplier(StatusEffectStatModifierTarget target, float value)
        {
            CharacterStatusEffectGuardConfig guardConfig = this.GuardConfig;

            if (guardConfig == null) return Mathf.Max(0f, value);

            switch (target)
            {
                case StatusEffectStatModifierTarget.MovementSpeedScale: 
                    return Mathf.Clamp(value, guardConfig.MinMovementSpeedScale, guardConfig.MaxMovementSpeedScale);

                case StatusEffectStatModifierTarget.DamageReceived:     
                    return Mathf.Max(guardConfig.MinDamageTakenScale, value);


                case StatusEffectStatModifierTarget.DamageDealt:
                    return Mathf.Max(guardConfig.MinDamageDealtScale, value);

                case StatusEffectStatModifierTarget.KnockbackReceived:
                    return Mathf.Max(guardConfig.MinKnockbackTakenScale, value);

                case StatusEffectStatModifierTarget.KnockbackDealt:
                    return Mathf.Max(guardConfig.MinKnockbackDealtScale, value);

                case StatusEffectStatModifierTarget.FPCost:
                case StatusEffectStatModifierTarget.StaminaCost:
                    return Mathf.Max(guardConfig.MinCostScale, value);

                default:
                    return Mathf.Max(0f, value);
            }
        }

        private float ClampAddFlat(StatusEffectStatModifierTarget target, float value)
        {
            CharacterStatusEffectGuardConfig guardConfig = this.GuardConfig;

            if (guardConfig == null) return value;

            // Preserve existing regeneration guard semantics.
            if (!guardConfig.AllowNegativeRegen)
            {
                if (target == StatusEffectStatModifierTarget.StaminaRegenRate && value < 0f)
                {
                    value = 0f;
                }

                if (target == StatusEffectStatModifierTarget.StaminaRegenDelayDelta && value < 0f)
                {
                    value = 0f;
                }
            }

            return value;
        }
    }
}