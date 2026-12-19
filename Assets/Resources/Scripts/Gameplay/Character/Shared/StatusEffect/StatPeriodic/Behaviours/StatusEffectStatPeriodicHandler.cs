using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public sealed class StatusEffectStatPeriodicHandler : StatusEffectContributionHandlerBase
    {
        // --- References ---
        // One authoritative periodic consumer per resource target.
        private readonly Dictionary<StatusEffectStatPeriodicTarget, IStatusEffectStatPeriodicConsumer> _consumers = new();

        // --- Runtime ---
        // A stable identity based on the runtime source effect and the contribution's original index in its profile.
        private Dictionary<(RuntimeStatusEffect source, int contributionIndex), RuntimeStatusEffectStatPeriodicStream> _streams = new();

        // --- Public APIs ---
        public override void Recompute()
        {
            if (!this.EnsureBound()) return;

            var nextStreams = new Dictionary<(RuntimeStatusEffect source, int contributionIndex), RuntimeStatusEffectStatPeriodicStream>();

            var streamsByTarget = new Dictionary<StatusEffectStatPeriodicTarget, List<RuntimeStatusEffectStatPeriodicStream>>();

            foreach (var effect in this.RuntimeStatusEffects)
            {
                if (!StatusEffectStatPeriodicHandler.IsActive(effect)) continue;

                var rawEntries = effect.Profile.StatPeriodics;
                if (rawEntries == null) continue;

                for (int i = 0; i < rawEntries.Count; ++i)
                {
                    var rawEntry = rawEntries[i];

                    if (rawEntry == null || !rawEntry.IsEnabled) continue;

                    if (!StatusEffectStatPeriodicUtility.ValidateMethod(rawEntry.Target, rawEntry.Method)) continue;

                    // Resolve potency and stack scaling.
                    float scaledAmountPerSecond = rawEntry.AmountPerSecond * effect.Potency * effect.CurrentStacks;

                    // Apply guards.
                    float amountPerSecond = this.ClampAmount(rawEntry.Target, scaledAmountPerSecond);
                    if (float.IsNaN(amountPerSecond) || float.IsInfinity(amountPerSecond) || amountPerSecond <= 0f) continue;

                    float tickInterval = this.ClampInterval(rawEntry.TickInterval);
                    if (float.IsNaN(tickInterval) || float.IsInfinity(tickInterval) || tickInterval <= 0f) continue;

                    // Preserve the existing scaled contribution contract.
                    var scaledEntry = rawEntry.Clone();

                    scaledEntry.AmountPerSecond = scaledAmountPerSecond;

                    var key = (effect, i);

                    // Create a new stream only when no existing stream represents this particular contribution.
                    if (!_streams.TryGetValue(key, out var stream))
                    {
                        stream = new RuntimeStatusEffectStatPeriodicStream(scaledEntry, effect, tickInterval, amountPerSecond);
                    }
                    else
                    {
                        // Preserve the existing accumulator.
                        stream.UpdateContribution(scaledEntry, tickInterval, amountPerSecond);
                    }

                    nextStreams.Add(key, stream);

                    if (!streamsByTarget.TryGetValue(rawEntry.Target, out var streams))
                    {
                        streams = new List<RuntimeStatusEffectStatPeriodicStream>();

                        streamsByTarget.Add(rawEntry.Target,streams);
                    }

                    streams.Add(stream);
                }
            }

            // Replace the active stream map with the reconciled map. Existing valid stream instances remain unchanged.
            _streams = nextStreams;

            // Distribute relevant streams to resource consumers.
            foreach (var pair in _consumers)
            {
                if (!streamsByTarget.TryGetValue(pair.Key, out var streams))
                {
                    streams = new List<RuntimeStatusEffectStatPeriodicStream>();
                }

                pair.Value.SetActivePeriodicStreams(streams);
            }
        }

        public override void ClearAndApply()
        {
            _streams.Clear();

            var emptyStreams = Array.Empty<RuntimeStatusEffectStatPeriodicStream>();

            foreach (var consumer in _consumers.Values)
            {
                consumer.SetActivePeriodicStreams(emptyStreams);
            }
        }

        // --- Helpers ---
        // 1. Consumer Registration
        protected override void RegisterConsumers()
        {
            _consumers.Clear();

            var behaviours = this.StatusEffectController.GetStatusEffectConsumerBehaviours();

            foreach (var behaviour in behaviours)
            {
                if (behaviour is not IStatusEffectStatPeriodicConsumer consumer) continue;

                if (_consumers.ContainsKey(consumer.Target))
                {
                    Debug.LogError($"[{this.BrainBehaviour.CharacterName}.{nameof(StatusEffectStatPeriodicHandler)}] Multiple periodic consumers for {consumer.Target}; only the first will be used.", this);
                    continue;
                }

                _consumers.Add(consumer.Target, consumer);
            }
        }

        // 2. Guard Configuration
        private float ClampInterval(float value)
        {
            CharacterStatusEffectGuardConfig guard = this.GuardConfig;

            if (guard == null) return Mathf.Max(0.01f, value);

            return Mathf.Clamp(value, guard.MinTickInterval, guard.MaxTickInterval);
        }

        private float ClampAmount(StatusEffectStatPeriodicTarget target, float value)
        {
            CharacterStatusEffectGuardConfig guard = this.GuardConfig;

            if (guard == null) return Mathf.Max(0f, value);

            switch (target)
            {
                case StatusEffectStatPeriodicTarget.HP:
                    return Mathf.Clamp(value, 0f, guard.MaxHPPerSecond);

                case StatusEffectStatPeriodicTarget.FP:
                    return Mathf.Clamp(value, 0f, guard.MaxFPPerSecond);

                case StatusEffectStatPeriodicTarget.Stamina:
                    return Mathf.Clamp(value, 0f, guard.MaxStaminaPerSecond);

                default:
                    return 0f;
            }
        }

        // --- Binding Hooks ---
        protected override void OnUnbound(StatusEffectController brainBehaviour)
        {
            _streams.Clear();

            _consumers.Clear();

            base.OnUnbound(brainBehaviour);
        }
    }
}