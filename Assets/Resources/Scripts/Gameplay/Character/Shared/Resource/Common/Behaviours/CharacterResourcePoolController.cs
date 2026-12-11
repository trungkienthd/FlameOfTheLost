using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class CharacterResourcePoolController : CharacterBehaviourControllerBase, 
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
                int clampedValue = Mathf.Clamp(value, 0, this.MaxValue);
                if (_currentValue == clampedValue) return;

                _currentValue = clampedValue;
                this.OnValueChanged?.Invoke(_currentValue, this.MaxValue);
            }
        }
        public int MaxValue
        {
            get => _maxValue;
            protected set => _maxValue = Mathf.Max(1, value);
        }

        //  2. Status Effect Stat Modifiers
        [Header("Runtime - Status Effects Stat Modifiers (General Cost)")]
        [SerializeField] private float _costMultiplier = 1.0f;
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
        //      3.1. Stat Periodic Target Type
        public abstract StatusEffectStatPeriodicTarget Target
        {
            get;
        }

        //      3.2. Stat Periodic streams injected by StatPeriodicHandler.Recompute()
        [SerializeField] private List<RuntimeStatusEffectStatPeriodicStream> _runtimeStatPeriodicStreams = new();
        protected IReadOnlyList<RuntimeStatusEffectStatPeriodicStream> RuntimeStatPeriodicStreams => _runtimeStatPeriodicStreams;

        //  4. Death Disable State (Runtime)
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

            this.TickStatPeriodic(Time.deltaTime);
        }

        // --- Public APIs ---
        //  1. Compute effective cost value after modifiers
        public int ComputeEffectiveCostValue(int baseCostValue)
        {
            if (baseCostValue <= 0) return 0;

            float rawValue = baseCostValue * this.CostMultiplier + this.CostAdditiveFlat;
            return Mathf.Max(0, Mathf.CeilToInt(rawValue));
        }

        //  2. Adds immediately (e.g., item, script action). Does not change regen timers.
        public virtual void Restore(int amount)
        {
            if (this.IsDeathDisabled) return;
            if (amount <= 0) return;

            this.ApplyRawDelta(+amount);
        }

        //  3. Can spend check
        public virtual bool CanSpendCost(int baseCostValue)
        {
            if (this.IsDeathDisabled) return false;

            int effectiveCostValue = this.ComputeEffectiveCostValue(baseCostValue);
            return this.CurrentValue >= effectiveCostValue;
        }

        //  4. Spend immediately (No regen timers).
        public virtual bool TrySpendCost(int baseCostValue)
        {
            if (baseCostValue < 0) return false;   
            if (baseCostValue == 0) return true;   
            if (!this.CanSpendCost(baseCostValue)) return false;

            int effectiveCostValue = this.ComputeEffectiveCostValue(baseCostValue);
            this.CurrentValue -= effectiveCostValue;

            return true;
        }

        //  5. Direct setters
        public virtual void SetCurrentValue(int amount)
        {
            this.CurrentValue = amount;
        }
        public virtual void SetMaxValue(int amount, bool keepRatio = true)
        {
            amount = Mathf.Max(1, amount);
            if (amount == this.MaxValue) return;

            float ratio = (this.MaxValue > 0) ? (float)this.CurrentValue / this.MaxValue : 1f;
            this.MaxValue = amount;

            if (keepRatio)
            {
                this.CurrentValue = Mathf.RoundToInt(ratio * this.MaxValue);
            }
            else
            {
                this.CurrentValue = Mathf.Min(this.CurrentValue, this.MaxValue);
            }
        }

        //  6. IStatusEffectStatModifierMultiplierConsumer & IStatusEffectStatModifierAdditiveConsumer implementation
        public abstract void SetStatusEffectStatModifierMultiplier(StatusEffectStatModifierTarget target, float multiplier);
        public abstract void SetStatusEffectStatModifierAdditiveFlat(StatusEffectStatModifierTarget target, float additiveFlat);

        //  7. IStatusEffectStatPeriodicConsumer implementation
        public virtual void SetActivePeriodicStreams(IReadOnlyList<RuntimeStatusEffectStatPeriodicStream> streams)
        {
            // Store a copy so each consumer owns its own accumulators
            _runtimeStatPeriodicStreams.Clear();
            if (streams == null) return;

            for (int i = 0; i < streams.Count; i++)
            {
                var s = streams[i];
                if (s == null) continue;

                // Copy stream, accumulator starts at 0 for this consumer
                _runtimeStatPeriodicStreams.Add(new RuntimeStatusEffectStatPeriodicStream(s.StatPeriodicContribution, s.Source, s.TickInterval, s.TickAmountPerSecond));
            }
        }

        //  8. Character Refresh
        public virtual void RefreshPoolAfterPlace(CharacterRefreshContext context)
        {
            this.IsDeathDisabled = false;

            _runtimeStatPeriodicStreams.Clear();
            this.SetCurrentValue(this.MaxValue);
        }

        //  9. Character Death Handling (Disable resource pool depletion if death is disabled)
        public virtual void DisableResourcePoolAfterCharacterDeath(CharacterDeathContext context)
        {
            this.IsDeathDisabled = true;
            _runtimeStatPeriodicStreams.Clear();
        }

        // --- Helpers ---
        //  1. Subclass-specific application of a stat periodic tick
        protected abstract void ApplyStatPeriodicTick(StatusEffectStatPeriodicContributionEntry periodic, int tickAmount, RuntimeStatusEffect source);

        //  2. Ticking stat periodic streams
        protected virtual void TickStatPeriodic(float dt)
        {
            if (dt <= 0f) return;
            if (this.IsDeathDisabled) return;

            if (_runtimeStatPeriodicStreams == null || this.RuntimeStatPeriodicStreams.Count == 0) return;

            for (int i = 0; i < this.RuntimeStatPeriodicStreams.Count; i++)
            {
                var stream = this.RuntimeStatPeriodicStreams[i];

                if (stream == null) continue;
                if (stream.TickInterval <= 0f) continue;

                // Accumulate.
                stream.Accumulator += dt;

                // Tick as needed.
                while (stream.Accumulator >= stream.TickInterval)
                {
                    stream.Accumulator -= stream.TickInterval;

                    float rawTick = stream.TickAmountPerSecond * stream.TickInterval;

                    int tickAmount = Mathf.CeilToInt(rawTick);
                    if (tickAmount <= 0) continue;

                    this.ApplyStatPeriodicTick(stream.StatPeriodicContribution, tickAmount, stream.Source);

                    // A periodic tick may confirm permanent death.
                    if (this.IsDeathDisabled) return;
                }
            }
        }

        //  3. Applies a raw signed delta directly to the resource pool.
        //      Positive = restore/regen, Negative = drain/cost.
        //      No damage or side effects are applied here.
        protected void ApplyRawDelta(int delta)
        {
            if (delta == 0) return;

            int newValue = this.CurrentValue + delta;
            newValue = Mathf.Clamp(newValue, 0, this.MaxValue);

            if (newValue == this.CurrentValue) return;

            this.CurrentValue = newValue;
        }

        //  4. FOTL Base Behaviour Overrides
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            _maxValue = Mathf.Max(1, _maxValue);

            // Initial spawn/scene-load behaviour: resource starts full.
            // Use backing field directly to avoid firing OnValueChanged during Awake.
            _currentValue = _maxValue;
        }
        protected override void InitializePregameplayState()
        {
            base.InitializePregameplayState();

            this.OnValueChanged?.Invoke(this.CurrentValue, this.MaxValue);
        }
    }
}
