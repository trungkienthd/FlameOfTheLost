using System;
using UnityEngine;

namespace FlameOfTheLost
{
    public class StaminaController : CharacterResourcePoolController
    {
        // --- Configs ---
        //  1. Regeneration Configuration
        [Header("Configs - Regeneration")]
        [SerializeField] private float _staminaRegenRate = 5f;      // Stamina points per second
        [SerializeField] private float _staminaRegenDelay = 1.0f;   // seconds after spending before regen resumes
        public float StaminaRegenRate => _staminaRegenRate;
        public float StaminaRegenDelay => _staminaRegenDelay;

        //  2. Fatigue
        [Header("Configs - Reserve / Exhaustion")]
        [SerializeField] private float _minStaminaReserve = 0;
        [SerializeField] private float _exhaustedThresholdRatio = 0.1f; // 10% => exhausted
        public float MinStaminaReserve => _minStaminaReserve;
        public float ExhaustedThresholdRatio => _exhaustedThresholdRatio;

        // --- Runtime ---
        //  1. Runtime regen state
        private float _regenResumeTime;
        private float _regenAccumulator;
        public float RegenResumeTime
        {
            get => _regenResumeTime;
            private set => _regenResumeTime = value;
        }
        public float RegenAccumulator
        {
            get => _regenAccumulator;
            private set => _regenAccumulator = value;
        }

        //  2. Stamina-related states
        [Header("Runtime - Stamina-related states")]
        [SerializeField] private bool _isFatigued = false;
        public bool IsFatigued
        {
            get => _isFatigued;
            private set
            {
                if (_isFatigued == value) return;

                _isFatigued = value;
                this.OnFatigueStateChanged?.Invoke(_isFatigued);
            }
        }

        //  3. Status Effects Stat Modifiers
        [Header("Runtime - Status Effects Stat Modifier")]
        [SerializeField] private float _staminaRegenRateAdditiveFlat = 0f;
        [SerializeField] private float _staminaRegenDelayAdditiveFlat = 0f;
        public float StaminaRegenRateAdditiveFlat
        {
            get => _staminaRegenRateAdditiveFlat;
            private set => _staminaRegenRateAdditiveFlat = value;
        }
        public float StaminaRegenDelayAdditiveFlat
        {
            get => _staminaRegenDelayAdditiveFlat;
            private set => _staminaRegenDelayAdditiveFlat = value;
        }

        //  4. Status Effect Stat Periodic
        public override StatusEffectStatPeriodicTarget Target => StatusEffectStatPeriodicTarget.Stamina;

        // --- Events ---
        public event Action<bool> OnFatigueStateChanged; // (isFatigued)

        protected override void Update()
        {
            if (this.IsDeathDisabled) return;

            if (this.CharacterRootController != null && this.CharacterRootController.IsIncapacitated) return;

            base.Update();

            // Periodic effects may have caused a lifecycle transition.
            if (this.IsDeathDisabled) return;

            if (this.CharacterRootController != null && this.CharacterRootController.IsIncapacitated) return;

            this.TickRegen(Time.deltaTime);
        }

        // --- Public APIs ---
        //  1.1 Computes the "effective" regen parameters given base values + status effect modifiers
        public float EffectiveStaminaRegenRate => Mathf.Max(0f, this.StaminaRegenRate + this.StaminaRegenRateAdditiveFlat);

        //  1.2. Computes the "effective" regen delay given base value + status effect modifiers
        public float EffectiveRegenDelay => Mathf.Max(0f, this.StaminaRegenDelay + this.StaminaRegenDelayAdditiveFlat);

        //  2. Compute the "effective" stamina cost
        public override bool CanSpendEffectiveCost(int effectiveCostValue)
        {
            if (!base.CanSpendEffectiveCost(effectiveCostValue)) return false;

            if (this.CharacterRootController != null && this.CharacterRootController.IsIncapacitated) return false;

            if (effectiveCostValue == 0) return true;

            int reserveInt = Mathf.FloorToInt(this.MinStaminaReserve);

            int staminaAfterCost = this.CurrentValue - effectiveCostValue;

            return staminaAfterCost >= reserveInt;
        }

        //  4. Direct Setters Overrides
        //      4.1. Current Value Setter  
        public override void SetCurrentValue(int amount)
        {
            this.RegenResumeTime = 0f;
            this.RegenAccumulator = 0f;

            base.SetCurrentValue(amount);
        }

        //  5. Status Effect Stat Modifier Handlers
        public override void SetStatusEffectStatModifierMultiplier(StatusEffectStatModifierTarget target, float multiplier)
        {
            switch (target)
            {
                case StatusEffectStatModifierTarget.StaminaCost:
                    this.CostMultiplier = Mathf.Max(0f, multiplier);
                    break;
            }
        }
        public override void SetStatusEffectStatModifierAdditiveFlat(StatusEffectStatModifierTarget target, float additiveFlat)
        {
            switch (target)
            {
                case StatusEffectStatModifierTarget.StaminaCost:
                    this.CostAdditiveFlat = additiveFlat;
                    break;
                case StatusEffectStatModifierTarget.StaminaRegenRate:
                    this.StaminaRegenRateAdditiveFlat = additiveFlat;
                    break;
                case StatusEffectStatModifierTarget.StaminaRegenDelayDelta:
                    this.StaminaRegenDelayAdditiveFlat = additiveFlat;
                    break;
            }
        }

        //  6. Refresh Pool for Respawning
        public override void RefreshPoolAfterPlace(CharacterRefreshContext context)
        {
            base.RefreshPoolAfterPlace(context);

            this.RegenResumeTime = 0f;
            this.RegenAccumulator = 0f;

            this.EvaluateFatigueState();
        }

        // --- Internal APIs ---
        internal override void CommitEffectiveCostWithoutNotification(int effectiveCostValue)
        {
            base.CommitEffectiveCostWithoutNotification(effectiveCostValue);

            if (effectiveCostValue <= 0) return;

            this.ApplyRegenDelayAfterDrain();
        }

        // --- Helpers ---
        protected override void OnPoolValueChanged()
        {
            base.OnPoolValueChanged();

            this.EvaluateFatigueState();
        }

        private void TickRegen(float dt)
        {
            if (dt <= 0) return;
            if (this.CurrentValue >= this.MaxValue) return;

            // Wait for regen delay after spending
            if (Time.time < this.RegenResumeTime) return;

            float rate = this.EffectiveStaminaRegenRate;
            if (rate <= 0f) return;

            this.RegenAccumulator += rate * dt;

            // Convert float accumulation -> int points
            int delta = Mathf.FloorToInt(this.RegenAccumulator);
            if (delta <= 0) return;

            this.RegenAccumulator -= delta;
            this.ApplyRawDelta(+delta);
        }
        private void EvaluateFatigueState()
        {
            float threshold = this.MaxValue * this.ExhaustedThresholdRatio;
            bool newFatigueState = this.CurrentValue <= Mathf.FloorToInt(threshold);

            if (newFatigueState != this.IsFatigued)
            {
                this.IsFatigued = newFatigueState;
            }
        }
        private void ApplyRegenDelayAfterDrain()
        {
            this.RegenResumeTime = Time.time + this.EffectiveRegenDelay;
            this.RegenAccumulator = 0f;
        }

        protected override void ApplyStatPeriodicTick(StatusEffectStatPeriodicContributionEntry periodic, int tickAmount, RuntimeStatusEffect source)
        {
            if (periodic == null) return;
            if (tickAmount <= 0) return;
            if (periodic.Target != StatusEffectStatPeriodicTarget.Stamina) return;

            switch (periodic.Method)
            {
                case StatusEffectStatPeriodicMethodType.Drain:
                    this.ApplyRawDelta(-tickAmount);
                    if (periodic.StaminaDrainTriggersRegenDelay) this.ApplyRegenDelayAfterDrain();
                    break;

                case StatusEffectStatPeriodicMethodType.Restore:
                    this.ApplyRawDelta(+tickAmount);
                    break;

                // Not recommended, but predictable fallback:
                case StatusEffectStatPeriodicMethodType.Damage:
                    this.ApplyRawDelta(-tickAmount);
                    if (periodic.StaminaDrainTriggersRegenDelay) this.ApplyRegenDelayAfterDrain();
                    Debug.LogWarning($"[{this.gameObject.name}.StaminaController] Stamina periodic Damage used. Prefer Drain.");
                    break;

                case StatusEffectStatPeriodicMethodType.Heal:
                    this.ApplyRawDelta(+tickAmount);
                    Debug.LogWarning($"[{this.gameObject.name}.StaminaController] Stamina periodic Heal used. Prefer Restore.");
                    break;
            }

            this.EvaluateFatigueState();
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            this.RegenResumeTime = 0f;
            this.RegenAccumulator = 0f;

            this.EvaluateFatigueState();
        }
    }
}