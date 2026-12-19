using System;
using UnityEngine;

namespace FlameOfTheLost
{
    [Serializable]
    public sealed class RuntimeStatusEffectStatPeriodicStream
    {
        // --- Identity ---
        [SerializeField] private StatusEffectStatPeriodicContributionEntry _periodicContribution;
        public StatusEffectStatPeriodicContributionEntry StatPeriodicContribution
        {
            get => _periodicContribution;
            private set => _periodicContribution = value;
        }

        private RuntimeStatusEffect _source;
        public RuntimeStatusEffect Source
        {
            get => _source;
            private set => _source = value;
        }

        // --- Resolved Configuration ---
        [SerializeField] private float _tickInterval;
        [SerializeField] private float _tickAmountPerSecond;
        public float TickInterval
        {
            get => _tickInterval;
            private set => _tickInterval = value;
        }
        public float TickAmountPerSecond
        {
            get => _tickAmountPerSecond;
            private set => _tickAmountPerSecond = value;
        }

        // --- Runtime ---
        [SerializeField] private float _accumulator;
        public float Accumulator
        {
            get => _accumulator;
            set => _accumulator = value;
        }

        // --- Constructor ---
        public RuntimeStatusEffectStatPeriodicStream(StatusEffectStatPeriodicContributionEntry periodic, RuntimeStatusEffect source, float tickInterval, float amountPerSecond)
        {
            this.StatPeriodicContribution = periodic;

            this.Source = source;

            this.TickInterval = tickInterval;

            this.TickAmountPerSecond = amountPerSecond;

            this.Accumulator = 0f;
        }

        // --- Internal APIs ---
        internal void UpdateContribution(StatusEffectStatPeriodicContributionEntry periodic, float tickInterval, float amountPerSecond)
        {
            this.StatPeriodicContribution = periodic;

            this.TickInterval = tickInterval;

            this.TickAmountPerSecond = amountPerSecond;

            // Do not reset Accumulator. Tick progress is preserved when the stream is updated.
        }
    }
}