using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public class StatusEffectFlagHandler : StatusEffectContributionHandlerBase
    {
        // --- References ---
        private List<IStatusEffectFlagConsumer> _flagConsumers = new();
        private List<IStatusEffectFlagConsumer> FlagConsumers => _flagConsumers;

        // --- Runtime ---
        [Header("Runtime - SE Flag Active Map")]
        [SerializeField] private StatusEffectFlagActiveMap _flagActiveMap = new();
        private static readonly StatusEffectFlagTarget[] KnownFlags = (StatusEffectFlagTarget[])Enum.GetValues(typeof(StatusEffectFlagTarget));

        // --- Events ---
        public event Action OnFlagsRecomputed;

        // --- Public APIs ---
        // 1. Flag Query
        public bool HasFlag(StatusEffectFlagTarget flag)
        {
            if (flag == StatusEffectFlagTarget.None) return false;

            return _flagActiveMap.TryGetValue(flag, out bool isActive) && isActive;
        }

        // 2. Reset
        public override void ClearAndApply()
        {
            _flagActiveMap.Clear();

            this.ApplyAllKnownFlagsAsInactiveToConsumers();

            this.OnFlagsRecomputed?.Invoke();
        }

        // 3. Recompute
        public override void Recompute()
        {
            _flagActiveMap.Clear();

            if (!this.IsBound)
            {
                this.ApplyAllKnownFlagsAsInactiveToConsumers();

                this.OnFlagsRecomputed?.Invoke();

                return;
            }

            var runtimeStatusEffects = this.RuntimeStatusEffects;

            if (runtimeStatusEffects == null || runtimeStatusEffects.Count == 0)
            {
                this.ApplyAllKnownFlagsAsInactiveToConsumers();

                this.OnFlagsRecomputed?.Invoke();

                return;
            }

            foreach (var effect in runtimeStatusEffects)
            {
                if (!StatusEffectFlagHandler.IsActive(effect)) continue;

                var flags = effect.RuntimeFlags;
                if (flags == null || flags.Count == 0) continue;

                foreach (var flag in flags)
                {
                    if (flag == null) continue;
                    if (!flag.IsEnabled) continue;
                    if (flag.Flag == StatusEffectFlagTarget.None) continue;

                    _flagActiveMap[flag.Flag] = true;
                }
            }

            this.ApplyFlagsToConsumers();

            this.OnFlagsRecomputed?.Invoke();
        }

        // --- Helpers ---
        // 1. Consumer Registration
        protected override void RegisterConsumers()
        {
            _flagConsumers.Clear();

            if (this.StatusEffectController == null) return;

            var behaviours = this.StatusEffectController.GetStatusEffectConsumerBehaviours();

            foreach (var behaviour in behaviours)
            {
                if (behaviour is IStatusEffectFlagConsumer consumer)
                {
                    this.FlagConsumers.Add(consumer);
                }
            }
        }

        // 2. Consumer Distribution
        private void ApplyFlagsToConsumers()
        {
            if (this.FlagConsumers == null || this.FlagConsumers.Count == 0) return;

            foreach (var consumer in this.FlagConsumers)
            {
                foreach (StatusEffectFlagTarget flagType in KnownFlags)
                {
                    if (flagType == StatusEffectFlagTarget.None) continue;

                    bool isActive = _flagActiveMap.TryGetValue(flagType, out bool active) && active;

                    consumer.SetStatusEffectFlag(flagType, isActive);
                }
            }
        }

        private void ApplyAllKnownFlagsAsInactiveToConsumers()
        {
            if (this.FlagConsumers == null || this.FlagConsumers.Count == 0) return;

            foreach (var consumer in this.FlagConsumers)
            {
                foreach (StatusEffectFlagTarget flagType in KnownFlags)
                {
                    if (flagType == StatusEffectFlagTarget.None) continue;

                    consumer.SetStatusEffectFlag(flagType, false);
                }
            }
        }
    }
}