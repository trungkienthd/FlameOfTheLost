using System;
using UnityEngine;

namespace FlameOfTheLost
{
    public class HPController : CharacterResourcePoolController, IDamageable, IVirtualHPGrantedConsumer
    {
        // --- References ---
        private CharacterVisualController VisualController => this.CharacterRootController != null
            ? this.CharacterRootController.VisualController
            : null;
        private CharacterRebirthController RebirthController => this.CharacterRootController != null
            ? this.CharacterRootController.RebirthController
            : null;

        // --- Runtime ---
        //  1. Status Effect Stat Modifier
        //      1.1. Damage Received Modifiers
        [Header("Runtime - Damage Received Modifiers")]
        [SerializeField] private float _damageReceivedMultiplier = 1f;
        [SerializeField] private float _damageReceivedAdditiveFlat = 0f;
        public float DamageReceivedMultiplier
        {
            get => _damageReceivedMultiplier;
            private set => _damageReceivedMultiplier = Mathf.Max(0f, value);
        }
        public float DamageReceivedAdditiveFlat
        {
            get => _damageReceivedAdditiveFlat;
            private set => _damageReceivedAdditiveFlat = value;
        }

        //      1.2. Virtual HP: External damage affects this first before Current HP, however HP self-cost does not affect this.
        [Header("Runtime - Virtual HP")]
        [SerializeField] private int _currentVirtualHP;
        [SerializeField] private int _maxVirtualHP;
        public int CurrentVirtualHP
        {
            get => _currentVirtualHP;
            private set => _currentVirtualHP = Mathf.Clamp(value, 0, this.MaxVirtualHP);
        }
        public int MaxVirtualHP
        {
            get => _maxVirtualHP;
            private set => _maxVirtualHP = Mathf.Clamp(value, 0, this.MaxValue);
        }

        //  2. Life State (Runtime)
        [Header("Runtime - Life State")]
        [SerializeField] private CharacterLifeState _lifeState = CharacterLifeState.Alive;
        public CharacterLifeState LifeState => _lifeState;
        public bool IsAlive         => this.LifeState == CharacterLifeState.Alive;
        public bool IsRebirthing    => this.LifeState == CharacterLifeState.Rebirthing;
        public bool IsDead          => this.LifeState == CharacterLifeState.Dead;
        public bool IsIncapacitated => this.LifeState != CharacterLifeState.Alive;

        [SerializeField] private CharacterDeathCauseEntry _lastDeathCause;
        public CharacterDeathCauseEntry LastDeathCause
        {
            get => _lastDeathCause;
            private set => _lastDeathCause = value;
        }

        //  3. Character Faction
        public CharacterFaction CharacterFaction => this.CharacterRootController.Faction;

        //  4. Status Effect Stat Periodic (Type)
        public override StatusEffectStatPeriodicTarget Target => StatusEffectStatPeriodicTarget.HP;

        // --- Events ---
        public event Action<int> OnDamageTaken;
        public event Action<int> OnHealed;
        public event Action<CharacterLifeState> OnLifeStateChanged;
        public event Action<CharacterDeathCauseEntry> OnDeath;
        public event Action<int, int> OnVirtualHPChanged;

        // --- Public APIs ---
        //  1. Primarily spend HP for damage taking (Virtual HP is considered first)
        public void TakeDamage(int damageAmount, CharacterDeathCauseEntry deathCause)
        {
            if (this.IsDead || this.IsDeathDisabled) return;
            if (damageAmount <= 0) return;

            // Apply DamageReceived modifiers (external damage only)
            int effectiveDamage = this.ComputeEffectiveDamageReceived(damageAmount);
            if (effectiveDamage <= 0) return;

            this.ApplyExternalHPDamage
            (
                effectiveDamage,
                bypassVirtualHP: false,
                deathCause: deathCause,
                fallbackReason: "External damage"
            );
        }

        //  2. Heal & Restore
        public void Heal(int healAmount)
        {
            if (!this.IsAlive || this.IsDeathDisabled) return;
            if (healAmount <= 0) return;

            this.Restore(healAmount);

            this.OnHealed?.Invoke(healAmount);
        }
        public override void Restore(int amount)
        {
            if (!this.IsAlive) return;

            base.Restore(amount);
        }

        //  3. Value setter
        public override void SetCurrentValue(int amount)
        {
            if (this.IsIncapacitated && amount > 0)
                return;

            base.SetCurrentValue(amount);
        }

        //  4. Kill: This will pass Virtual HP, and affect Current HP directly
        public void Kill(CharacterDeathCauseEntry deathCause)
        {
            if (this.IsDead) return;

            // Explicit Kill bypasses Rebirth eligibility.
            this.CurrentValue = 0;

            this.FinalizeDeath(deathCause, "Instant Kill");
        }

        //  5. TrySpend override not to account for Virtual HP, but only Current HP (Value)
        public bool TrySpendCost(int baseCostValue, CharacterDeathCauseEntry deathCause)
        {
            if (!this.IsAlive || this.IsDeathDisabled) return false;

            if (baseCostValue < 0) return false;
            if (baseCostValue == 0) return true;

            int effectiveCostValue = this.ComputeEffectiveCostValue(baseCostValue);

            this.CurrentValue -= effectiveCostValue;

            CharacterHPDepletionResult result = this.ResolveHPDepletion(deathCause, "HP self-cost", allowRebirth: false);

            this.VisualController?.PlaySelfCostSequence(result == CharacterHPDepletionResult.DeathConfirmed);

            return true;
        }
        public override bool TrySpendCost(int baseCostValue)
        {
            if (!this.CanSpendCost(baseCostValue)) return false;

            return this.TrySpendCost
            (
                baseCostValue,
                CharacterDeathCauseGenerationUtility.Self
                (
                    selfCharacter: this.CharacterRootController,
                    sourceObject: this.gameObject,
                    reason: "HP self-cost"
                )
            );
        }
        public override bool CanSpendCost(int baseCostValue)
        {
            if (!this.IsAlive) return false;
            if (this.IsDeathDisabled) return false;

            return base.CanSpendCost(baseCostValue);
        }

        // 6. Virtual HP handling
        //      6.1. Set Virtual HP granted from Status Effect Modifiers
        public void SetVirtualHPGranted(int grantedMaxVirtualHP)
        {
            grantedMaxVirtualHP = Mathf.Max(0, grantedMaxVirtualHP);

            int oldMaxVirtualHP = this.MaxVirtualHP;

            this.MaxVirtualHP = grantedMaxVirtualHP;

            int delta = this.MaxVirtualHP - oldMaxVirtualHP;

            // Incapacitated characters cannot receive Virtual HP.
            this.CurrentVirtualHP = this.IsAlive
                ? Mathf.Clamp(this.CurrentVirtualHP + delta, 0, this.MaxVirtualHP)
                : 0;

            this.OnVirtualHPChanged?.Invoke(this.CurrentVirtualHP, this.MaxVirtualHP);
        }

        //      6.2. Add Virtual HP
        public void RestoreVirtualHP(int amount)
        {
            if (!this.IsAlive || this.IsDeathDisabled) return;
            if (amount <= 0) return;

            this.CurrentVirtualHP = Mathf.Clamp(this.CurrentVirtualHP + amount, 0, this.MaxVirtualHP);

            this.OnVirtualHPChanged?.Invoke(this.CurrentVirtualHP, this.MaxVirtualHP);
        }

        //  7. Status Efect Stat Modifiers hooks
        public override void SetStatusEffectStatModifierMultiplier(StatusEffectStatModifierTarget target, float multiplier)
        {
            switch (target)
            {
                case StatusEffectStatModifierTarget.DamageReceived:
                    this.DamageReceivedMultiplier = multiplier;
                    return;
                case StatusEffectStatModifierTarget.HPCost:
                    this.CostMultiplier = multiplier;
                    return;
                default:
                    return;
            }
        }
        public override void SetStatusEffectStatModifierAdditiveFlat(StatusEffectStatModifierTarget target, float additiveFlat)
        {
            switch (target)
            {
                case StatusEffectStatModifierTarget.DamageReceived:
                    this.DamageReceivedAdditiveFlat = additiveFlat;
                    return;
                case StatusEffectStatModifierTarget.HPCost:
                    this.CostAdditiveFlat = additiveFlat;
                    return;
                default:
                    return;
            }
        }

        //  8. Refresh Pool for Placement
        public override void RefreshPoolAfterPlace(CharacterRefreshContext context)
        {
            // Reset lifecycle before the base class restores HP.
            _lifeState = CharacterLifeState.Alive;

            this.LastDeathCause = null;

            base.RefreshPoolAfterPlace(context);

            this.MaxVirtualHP = 0;
            this.CurrentVirtualHP = 0;

            this.OnVirtualHPChanged?.Invoke(this.CurrentVirtualHP, this.MaxVirtualHP);

            this.OnLifeStateChanged?.Invoke(this.LifeState);
        }

        // --- Internal APIs ---
        // 1. Complete an active Rebirth. Intended to be called only by CharacterRebirthController.
        internal bool TryCompleteRebirth(int restoredHP)
        {
            if (!this.IsRebirthing) return false;
            if (this.IsDeathDisabled) return false;
            if (this.RebirthController == null) return false;

            int resolvedHP = Mathf.Clamp(restoredHP, 1, this.MaxValue);

            this.LastDeathCause = null;

            // Establish the new life state before publishing HP changes.
            _lifeState = CharacterLifeState.Alive;

            this.CurrentValue = resolvedHP;

            // Protect against a subscriber causing another lifecycle transition.
            if (!this.IsAlive) return false;

            this.OnLifeStateChanged?.Invoke(this.LifeState);

            return this.IsAlive;
        }

        // --- Helpers ---
        //  1. Compute the effective damage received (for TakeDamage only)
        private int ComputeEffectiveDamageReceived(int baseDamage)
        {
            if (baseDamage <= 0) return 0;

            float raw = baseDamage * this.DamageReceivedMultiplier + this.DamageReceivedAdditiveFlat;
            // clamp to non-negative, then round up (same style as cost)
            return Mathf.Max(0, Mathf.CeilToInt(raw));
        }

        //  2. 
        private CharacterHPDepletionResult ResolveHPDepletion(CharacterDeathCauseEntry deathCause, string fallbackReason, bool allowRebirth)
        {
            if (this.IsDead) return CharacterHPDepletionResult.DeathConfirmed;

            if (this.IsRebirthing) return CharacterHPDepletionResult.RebirthStarted;

            if (this.CurrentValue > 0) return CharacterHPDepletionResult.None;

            CharacterRebirthController rebirthController = this.RebirthController;

            // Rebirth eligibility is owned by the Rebirth Controller.
            if (allowRebirth && rebirthController != null && rebirthController.CanBeginRebirth())
            {
                this.BeginRebirth(rebirthController, deathCause, fallbackReason);

                // Rebirth initialization can invoke lifecycle callbacks.
                if (this.IsDead) return CharacterHPDepletionResult.DeathConfirmed;

                if (this.IsRebirthing) return CharacterHPDepletionResult.RebirthStarted;

                // A callback may have already restored or refreshed the character.
                if (this.CurrentValue > 0) return CharacterHPDepletionResult.None;
            }

            // Rebirth is unavailable or could not be established.
            this.ConfirmTechnicalDeath(deathCause, fallbackReason);

            return CharacterHPDepletionResult.DeathConfirmed;
        }
        private void BeginRebirth(CharacterRebirthController rebirthController, CharacterDeathCauseEntry deathCause, string fallbackReason)
        {
            CharacterDeathCauseEntry resolvedCause = deathCause ?? CharacterDeathCauseGenerationUtility.Unknown(fallbackReason);

            _lifeState = CharacterLifeState.Rebirthing;

            this.LastDeathCause = null;

            this.CurrentVirtualHP = 0;

            // Initialize the Rebirth attempt first.
            rebirthController.BeginRebirth(resolvedCause);

            if (!this.IsRebirthing) return;

            this.OnVirtualHPChanged?.Invoke(this.CurrentVirtualHP, this.MaxVirtualHP);

            if (!this.IsRebirthing) return;

            this.OnLifeStateChanged?.Invoke(this.LifeState);
        }
        private void ConfirmTechnicalDeath(CharacterDeathCauseEntry deathCause, string fallbackReason)
        {
            if (this.IsDead) return;

            bool wasRebirthing = this.IsRebirthing;

            this.LastDeathCause = deathCause ?? CharacterDeathCauseGenerationUtility.Unknown(fallbackReason ?? "Unknown death cause");

            _lifeState = CharacterLifeState.Dead;

            this.CurrentValue = 0;

            if (wasRebirthing)
            {
                this.RebirthController?.NotifyRebirthInterrupted(this.LastDeathCause);
            }

            this.OnDeath?.Invoke(this.LastDeathCause);

            this.OnLifeStateChanged?.Invoke(this.LifeState);
        }
        private void FinalizeDeath(CharacterDeathCauseEntry deathCause, string fallbackReason)
        {
            if (this.IsDead) return;

            this.ConfirmTechnicalDeath(deathCause, fallbackReason);

            this.PlayDamageSequence(CharacterHPDepletionResult.DeathConfirmed);
        }
        private void PlayDamageSequence(CharacterHPDepletionResult result)
        {
            switch (result)
            {
                case CharacterHPDepletionResult.None:
                    this.VisualController?.PlayHitSequence(shouldPlayDieAfterHit: false);
                    break;

                case CharacterHPDepletionResult.RebirthStarted:
                    // Rebirth presentation is handled by the Visual Controller through the Incapacitation lifecycle.
                    break;

                case CharacterHPDepletionResult.DeathConfirmed:
                    this.VisualController?.PlayHitSequence(shouldPlayDieAfterHit: true);
                    break;
            }
        }

        //  4. External Damage
        private void ApplyExternalHPDamage(int effectiveDamage, bool bypassVirtualHP, CharacterDeathCauseEntry deathCause, string fallbackReason)
        {
            if (this.IsDead || this.IsDeathDisabled) return;
            if (effectiveDamage <= 0) return;

            if (this.IsRebirthing)
            {
                this.FinalizeDeath(deathCause, "Rebirth interrupted: " + fallbackReason);
                return;
            }

            int remainingDamage = effectiveDamage;

            // a. Virtual HP absorption.
            if (!bypassVirtualHP && this.CurrentVirtualHP > 0)
            {
                int absorbed = Mathf.Min(this.CurrentVirtualHP, remainingDamage);

                this.CurrentVirtualHP -= absorbed;
                remainingDamage -= absorbed;

                this.OnVirtualHPChanged?.Invoke(this.CurrentVirtualHP, this.MaxVirtualHP);
            }

            // b. Apply real HP damage.
            if (remainingDamage > 0)
            {
                this.CurrentValue -= remainingDamage;
                this.OnDamageTaken?.Invoke(remainingDamage);
            }

            // c. Resolve HP depletion.
            CharacterHPDepletionResult result = this.ResolveHPDepletion(deathCause, fallbackReason, allowRebirth: true);

            // d. Resolve presentation.
            this.PlayDamageSequence(result);
        }

        //  5. Apply periodic damage according to policies
        private void ApplyPeriodicDamage(int amount, bool treatAsTrueDamage, bool bypassVirtualHP, RuntimeStatusEffect sourceStatusEffect)
        {
            if (this.IsDead || this.IsDeathDisabled) return;
            if (amount <= 0) return;

            CharacterDeathCauseEntry deathCause = this.CreateDeathCauseFromStatusEffectSource(sourceStatusEffect);

            // Non-true damage is treated as HP self-cost.
            if (!treatAsTrueDamage)
            {
                if (this.IsRebirthing) return;

                this.TrySpendCost(amount, deathCause);
                return;
            }

            // True damage ignores DamageReceived modifiers.
            this.ApplyExternalHPDamage(amount, bypassVirtualHP, deathCause, "Status effect periodic damage");
        }

        //  5. Status Effect Stat Periodic handler
        protected override void ApplyStatPeriodicTick(StatusEffectStatPeriodicContributionEntry periodic, int tickAmount, RuntimeStatusEffect sourceStatusEffect)
        {
            if (periodic == null) return;
            if (tickAmount <= 0) return;
            if (this.IsDead) return;
            if (periodic.Target != StatusEffectStatPeriodicTarget.HP) return;

            switch (periodic.Method)
            {
                case StatusEffectStatPeriodicMethodType.Damage:
                    this.ApplyPeriodicDamage(tickAmount, periodic.TreatHPDamageAsTrueDamage, periodic.TrueDamageBypassVirtualHP, sourceStatusEffect);
                    break;

                case StatusEffectStatPeriodicMethodType.Heal:
                    this.Heal(tickAmount);
                    break;

                // Not recommended for HP, but make it robust:
                case StatusEffectStatPeriodicMethodType.Drain:
                    // interpret as cost
                    CharacterDeathCauseEntry deathCause = this.CreateDeathCauseFromStatusEffectSource(sourceStatusEffect);
                    this.TrySpendCost(tickAmount, deathCause);
                    break;

                case StatusEffectStatPeriodicMethodType.Restore:
                    // interpret as heal
                    this.Heal(tickAmount);
                    break;
            }
        }
        private CharacterDeathCauseEntry CreateDeathCauseFromStatusEffectSource(RuntimeStatusEffect source)
        {
            GameObject sourceObject = source != null ? source.Source : null;

            CharacterRootController sourceCharacter = sourceObject != null
                ? sourceObject.GetComponentInParent<CharacterRootController>()
                : null;

            return CharacterDeathCauseGenerationUtility.FromDamageSource
            (
                victim: this.CharacterRootController,
                sourceCharacter: sourceCharacter,
                sourceObject: sourceObject,
                reason: source?.Profile != null
                    ? $"Status effect: {source.Profile.name}"
                    : "Status effect periodic"
            );
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            _lifeState = CharacterLifeState.Alive;
            this.LastDeathCause = null;

            _maxVirtualHP = Mathf.Clamp(_maxVirtualHP, 0, this.MaxValue);
            _currentVirtualHP = Mathf.Clamp(_currentVirtualHP, 0, this.MaxVirtualHP);
        }
        protected override void InitializePregameplayState()
        {
            base.InitializePregameplayState();

            this.OnVirtualHPChanged?.Invoke(this.CurrentVirtualHP, this.MaxVirtualHP);
        }
    }
}
