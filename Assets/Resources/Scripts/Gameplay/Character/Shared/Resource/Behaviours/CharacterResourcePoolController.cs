using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class CharacterResourcePoolController : CharacterResourcesSubBehaviourBase,
        IStatusEffectStatModifierMultiplierConsumer,
        IStatusEffectStatModifierAdditiveConsumer,
        IStatusEffectStatPeriodicConsumer
    {
        // --- Runtime ---
        //  1. Resource Pool
        [Header("Runtime - Resource Pool Settings")]
        [SerializeField, Min(0)] private int _currentValue;
        [SerializeField, Min(1)] private int _maxValue = 100;

        public int CurrentValue
        {
            get => _currentValue;
            protected set
            {
                if (!this.SetRawCurrentValueWithoutNotification(value)) return;

                this.PublishValueChanged();
            }
        }

        public int MaxValue
        {
            get => _maxValue;
            protected set => _maxValue = Mathf.Max(1, value);
        }

        //  2. Status Effect Stat Modifiers
        [Header("Runtime - Status Effects Stat Modifiers (General Cost)")]
        [SerializeField] private float _costMultiplier = 1f;
        [SerializeField] private float _costAdditiveFlat = 0f;
        public float CostMultiplier
        {
            get => _costMultiplier;
            protected set => _costMultiplier = Mathf.Max(0f, value);
        }
        public float CostAdditiveFlat
        {
            get => _costAdditiveFlat;
            protected set => _costAdditiveFlat = value;
        }

        //  3. Status Effect Stat Periodic
        public abstract StatusEffectStatPeriodicTarget Target { get; }

        [SerializeField]
        private List<RuntimeStatusEffectStatPeriodicStream> _runtimeStatPeriodicStreams = new();
        protected IReadOnlyList<RuntimeStatusEffectStatPeriodicStream> RuntimeStatPeriodicStreams => _runtimeStatPeriodicStreams;

        private uint _periodicStreamVersion;

        //  4. Death Disable State
        [Header("Runtime - Death Disable")]
        [SerializeField] private bool _isDeathDisabled;
        public bool IsDeathDisabled
        {
            get => _isDeathDisabled;
            private set => _isDeathDisabled = value;
        }

        // --- Events ---
        public event Action<int, int> OnValueChanged;

        // --- Unity Callbacks ---
        protected virtual void Update()
        {
            if (this.IsDeathDisabled) return;

            HPController hp = this.ResourcesController?.HP;
            if (hp != null)
            {
                if (hp.HasRebirthReceivingProtection) return;

                // During Pre-Rebirth, only HP periodic contributions are evaluated.
                if (hp.IsPreRebirthing && this.Target != StatusEffectStatPeriodicTarget.HP) return;
            }

            this.TickStatPeriodic(Time.deltaTime);
        }

        // --- Public APIs ---
        //  1. Cost Calculation
        public int ComputeEffectiveCostValue(int baseCostValue)
        {
            if (baseCostValue <= 0) return 0;

            float rawValue = baseCostValue * this.CostMultiplier + this.CostAdditiveFlat;

            return Mathf.Max(0, Mathf.CeilToInt(rawValue));
        }

        //  2. Resource Restoration
        public virtual void Restore(int amount)
        {
            if (this.IsDeathDisabled) return;

            if (this.ResourcesController?.IsIncapacitated == true) return;

            if (amount <= 0) return;

            this.ApplyRawDelta(amount);
        }

        //  3. Cost Affordability
        public virtual bool CanSpendCost(int baseCostValue)
        {
            if (baseCostValue < 0) return false;

            int effectiveCostValue = this.ComputeEffectiveCostValue(baseCostValue);

            return this.CanSpendEffectiveCost(effectiveCostValue);
        }

        public virtual bool CanSpendEffectiveCost(int effectiveCostValue)
        {
            if (this.IsDeathDisabled) return false;

            if (this.ResourcesController?.IsIncapacitated == true) return false;

            if (effectiveCostValue < 0) return false;

            return this.CurrentValue >= effectiveCostValue;
        }

        //  4. Immediate Cost Payment
        public virtual bool TrySpendCost(int baseCostValue)
        {
            if (baseCostValue < 0) return false;

            int effectiveCostValue = this.ComputeEffectiveCostValue(baseCostValue);

            return this.TrySpendEffectiveCost(effectiveCostValue);
        }

        public bool TrySpendEffectiveCost(int effectiveCostValue)
        {
            if (!this.CanSpendEffectiveCost(effectiveCostValue)) return false;

            if (effectiveCostValue == 0) return true;

            this.CommitEffectiveCostWithoutNotification(effectiveCostValue);

            this.CompleteEffectiveCost(effectiveCostValue);

            return true;
        }

        //  5. Direct Value Setters
        public virtual void SetCurrentValue(int amount)
        {
            this.CurrentValue = amount;
        }

        public virtual void SetMaxValue(int amount, bool keepRatio = true)
        {
            amount = Mathf.Max(1, amount);

            if (amount == this.MaxValue) return;

            int previousCurrentValue = this.CurrentValue;

            float previousRatio = (float)this.CurrentValue / this.MaxValue;

            this.MaxValue = amount;

            int newCurrentValue = keepRatio
                ? Mathf.RoundToInt(previousRatio * this.MaxValue)
                : Mathf.Min(previousCurrentValue, this.MaxValue);

            newCurrentValue = this.ResolveCurrentValueAfterMaxChange(previousCurrentValue, newCurrentValue);

            this.SetRawCurrentValueWithoutNotification(newCurrentValue);

            this.OnMaxValueChanged();

            // Publish even when only MaxValue changed.
            this.PublishValueChanged();
        }

        //  6. Status Effect Stat Modifier Consumers
        public abstract void SetStatusEffectStatModifierMultiplier(StatusEffectStatModifierTarget target, float multiplier);
        public abstract void SetStatusEffectStatModifierAdditiveFlat(StatusEffectStatModifierTarget target, float additiveFlat);

        //  7. Status Effect Stat Periodic Consumer
        public virtual void SetActivePeriodicStreams(IReadOnlyList<RuntimeStatusEffectStatPeriodicStream> streams)
        {
            var previousStreams = _runtimeStatPeriodicStreams;

            var newStreams = new List<RuntimeStatusEffectStatPeriodicStream>();

            if (streams != null && !this.IsDeathDisabled)
            {
                var matched = new bool[previousStreams.Count];

                for (int i = 0; i < streams.Count; i++)
                {
                    var sourceStream = streams[i];

                    if (sourceStream == null) continue;

                    var newStream = new RuntimeStatusEffectStatPeriodicStream(sourceStream.StatPeriodicContribution, sourceStream.Source, sourceStream.TickInterval, sourceStream.TickAmountPerSecond);

                    // Preserve the accumulated time of a matching stream.
                    for (int j = 0; j < previousStreams.Count; j++)
                    {
                        if (matched[j]) continue;

                        var previousStream = previousStreams[j];

                        if (previousStream == null) continue;

                        if (!UnityEngine.Object.ReferenceEquals(previousStream.StatPeriodicContribution,    sourceStream.StatPeriodicContribution)) continue;
                        if (!UnityEngine.Object.ReferenceEquals(previousStream.Source,                      sourceStream.Source))                   continue;

                        if (!Mathf.Approximately(previousStream.TickInterval, sourceStream.TickInterval)) continue;

                        newStream.Accumulator = previousStream.Accumulator;

                        matched[j] = true;

                        break;
                    }

                    newStreams.Add(newStream);
                }
            }

            _runtimeStatPeriodicStreams = newStreams;

            unchecked
            {
                _periodicStreamVersion++;
            }
        }

        //  8. Character Refresh
        public virtual void RefreshPoolAfterPlace(CharacterRefreshContext context)
        {
            this.IsDeathDisabled = false;

            this.ClearPeriodicStreams();

            // Internal refreshment must bypass the ordinary resource modification restrictions.
            this.CurrentValue = this.MaxValue;
        }

        //  9. Character Death
        public virtual void DisableResourcePoolAfterCharacterDeath(CharacterDeathContext context)
        {
            this.IsDeathDisabled = true;

            this.ClearPeriodicStreams();
        }

        // --- Internal APIs ---
        // Called only after effective-cost validation.
        internal virtual void CommitEffectiveCostWithoutNotification(int effectiveCostValue)
        {
            this.SetRawCurrentValueWithoutNotification(this.CurrentValue - effectiveCostValue);
        }

        // Invoked after deductions have been committed.
        internal virtual void CompleteEffectiveCost(int effectiveCostValue)
        {
            if (effectiveCostValue <= 0) return;

            this.PublishValueChanged();
        }

        // --- Helpers ---
        //  1. Periodic Effects
        protected abstract void ApplyStatPeriodicTick(StatusEffectStatPeriodicContributionEntry periodic, int tickAmount, RuntimeStatusEffect source);

        protected virtual void TickStatPeriodic(float dt)
        {
            if (dt <= 0f) return;
            if (this.IsDeathDisabled) return;

            if (_runtimeStatPeriodicStreams == null || this.RuntimeStatPeriodicStreams.Count == 0) return;

            HPController hp = this.ResourcesController?.HP;

            CharacterLifeState? initialLifeState = hp?.LifeState;

            uint streamVersion = _periodicStreamVersion;

            for (int i = 0; i < this.RuntimeStatPeriodicStreams.Count; i++)
            {
                var stream = this.RuntimeStatPeriodicStreams[i];

                if (stream == null) continue;
                if (stream.TickInterval <= 0f) continue;

                stream.Accumulator += dt;

                while (stream.Accumulator >= stream.TickInterval)
                {
                    stream.Accumulator -= stream.TickInterval;

                    int tickAmount = Mathf.CeilToInt(stream.TickAmountPerSecond * stream.TickInterval);
                    if (tickAmount <= 0) continue;

                    this.ApplyStatPeriodicTick(stream.StatPeriodicContribution, tickAmount, stream.Source);

                    // A tick may cause permanent death.
                    if (this.IsDeathDisabled) return;

                    // A tick may change the periodic stream collection.
                    if (_periodicStreamVersion != streamVersion) return;

                    // Stop processing if the Character's life state changed.
                    if (hp != null && hp.LifeState != initialLifeState) return;

                    if (hp?.HasRebirthReceivingProtection == true) return;
                }
            }
        }

        private void ClearPeriodicStreams()
        {
            _runtimeStatPeriodicStreams.Clear();

            unchecked
            {
                _periodicStreamVersion++;
            }
        }

        //  2. Raw Resource Manipulation
        protected bool SetRawCurrentValueWithoutNotification(int value)
        {
            int clampedValue = Mathf.Clamp(value, 0, this.MaxValue);

            if (_currentValue == clampedValue) return false;

            _currentValue = clampedValue;

            return true;
        }

        protected void ApplyRawDelta(int delta)
        {
            if (delta == 0) return;

            this.CurrentValue += delta;
        }

        //  3. Value Change Hooks
        protected void PublishValueChanged()
        {
            this.OnPoolValueChanged();

            this.OnValueChanged?.Invoke(this.CurrentValue, this.MaxValue);
        }

        protected virtual void OnPoolValueChanged()
        {
        }

        protected virtual void OnMaxValueChanged()
        {
        }

        protected virtual int ResolveCurrentValueAfterMaxChange(int previousCurrentValue, int newCurrentValue)
        {
            return newCurrentValue;
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            _maxValue = Mathf.Max(1, _maxValue);
            _currentValue = _maxValue;
        }
        protected override void InitializePregameplayState()
        {
            base.InitializePregameplayState();

            this.PublishValueChanged();
        }
    }
}