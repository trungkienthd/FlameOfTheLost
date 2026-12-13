using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public sealed class RuntimeStatusEffect
    {
        // --- Identity ---
        public StatusEffectProfile Profile
        {
            get;
            internal set;
        }

        public uint RuntimeID
        {
            get;
            internal set;
        }

        public GameObject Source
        {
            get;
            internal set;
        }

        // --- Runtime ---
        //  1. Potency
        private float _potency = 1f;
        public float Potency
        {
            get => _potency;
            internal set
            {
                float resolvedValue = Mathf.Max(0f, value);

                if (_potency == resolvedValue) return;
                _potency = resolvedValue;

                this.InvalidateCache();
            }
        }

        //  2. Stacking
        private int _currentStacks = 1;
        public int CurrentStacks
        {
            get => _currentStacks;
            internal set
            {
                int resolvedValue = Mathf.Max(1, value);

                if (_currentStacks == resolvedValue) return;
                _currentStacks = resolvedValue;

                this.InvalidateCache();
            }
        }

        //  3. Lifetime
        public float RemainingDuration
        {
            get;
            internal set;
        }

        public bool IsPersistent => this.Profile != null && this.Profile.IsPersistent;
        public bool IsTimed => this.Profile != null && this.Profile.IsTimed;
        public bool IsExpired => this.Profile == null || (!this.IsPersistent && this.RemainingDuration <= 0f);
        public bool IsActive => this.Profile != null && !this.IsExpired;

        //  4. Cached Contributions
        private List<StatusEffectFlagContributionEntry> _flags;
        private List<StatusEffectStatModifierContributionEntry> _scaledStatModifiers;
        private List<StatusEffectStatPeriodicContributionEntry> _scaledStatPeriodic;
        public List<StatusEffectFlagContributionEntry> RuntimeFlags
        {
            get
            {
                if (_flags == null)
                {
                    var rawFlags = this.Profile?.Flags;

                    _flags = rawFlags != null
                        ? new List<StatusEffectFlagContributionEntry>(rawFlags)
                        : new List<StatusEffectFlagContributionEntry>(0);
                }

                return _flags;
            }

            private set => _flags = value;
        }

        public List<StatusEffectStatModifierContributionEntry> RuntimeScaledStatModifiers
        {
            get
            {
                if (_scaledStatModifiers == null)
                {
                    _scaledStatModifiers = StatusEffectUtility.BuildScaledContributions(this.Profile?.StatModifiers, this.Potency, this.CurrentStacks);
                }

                return _scaledStatModifiers;
            }

            private set => _scaledStatModifiers = value;
        }

        public List<StatusEffectStatPeriodicContributionEntry> RuntimeScaledStatPeriodics
        {
            get
            {
                if (_scaledStatPeriodic == null)
                {
                    _scaledStatPeriodic = StatusEffectUtility.BuildScaledContributions(this.Profile?.StatPeriodics, this.Potency, this.CurrentStacks);
                }

                return _scaledStatPeriodic;
            }

            private set => _scaledStatPeriodic = value;
        }

        //  5. Periodic Tick Accumulators
        private List<float> _periodicTickAccumulators;
        public List<float> PeriodicTickAccumulators
        {
            get
            {
                int count = this.RuntimeScaledStatPeriodics?.Count ?? 0;

                if (_periodicTickAccumulators == null || _periodicTickAccumulators.Count != count)
                {
                    _periodicTickAccumulators = new List<float>(count);

                    for (int i = 0; i < count; i++)
                    {
                        _periodicTickAccumulators.Add(0f);
                    }
                }

                return _periodicTickAccumulators;
            }

            private set => _periodicTickAccumulators = value;
        }

        // --- Internal APIs ---
        internal void TickDuration(float deltaTime)
        {
            if (!this.IsTimed) return;

            if (deltaTime <= 0f) return;

            this.RemainingDuration = Mathf.Max(0f, this.RemainingDuration - deltaTime);
        }

        internal void ResetDuration()
        {
            this.RemainingDuration = this.IsPersistent
                ? 0f
                : this.Profile?.Duration ?? 0f;
        }

        internal void InvalidateCache()
        {
            this.RuntimeFlags = null;

            this.RuntimeScaledStatModifiers = null;

            this.RuntimeScaledStatPeriodics = null;

            this.PeriodicTickAccumulators = null;
        }
    }
}