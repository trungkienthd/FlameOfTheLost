using System;
using UnityEngine;

namespace FlameOfTheLost
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HPDamageHandler))]
    [RequireComponent(typeof(HPVirtualHPHandler))]
    [RequireComponent(typeof(HPLifeStateHandler))]
    public class HPController : CharacterResourcePoolController,
        IDamageable,
        IVirtualHPGrantedConsumer
    {
        // --- References ---
        [Header("References (HPController) - HP Sub-Behaviours")]
        [SerializeField] private HPDamageHandler    _damageHandler;
        [SerializeField] private HPVirtualHPHandler _virtualHPHandler;
        [SerializeField] private HPLifeStateHandler _lifeStateHandler;
        private HPDamageHandler     DamageHandler       => _damageHandler;
        private HPVirtualHPHandler  VirtualHPHandler    => _virtualHPHandler;
        private HPLifeStateHandler  LifeStateHandler    => _lifeStateHandler;

        private CharacterVisualController VisualController => this.CharacterRootController?.VisualController;

        // --- Runtime ---
        //  1. Damage Received Modifiers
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

        //  2. Virtual HP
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

        //  3. Character Life State
        [Header("Runtime - Life State")]
        [SerializeField] private CharacterLifeState _lifeState = CharacterLifeState.Alive;
        public CharacterLifeState LifeState => _lifeState;

        [SerializeField] private CharacterDeathCauseEntry _lastDeathCause;
        public CharacterDeathCauseEntry LastDeathCause => _lastDeathCause;

        [SerializeField] private bool _isRebirthRefreshInProgress;
        public bool IsRebirthRefreshInProgress => _isRebirthRefreshInProgress;

        public bool IsAlive => this.LifeState == CharacterLifeState.Alive;
        public bool IsPreRebirthing => this.LifeState == CharacterLifeState.PreRebirthing;
        public bool IsRebirthing => this.LifeState == CharacterLifeState.Rebirthing;
        public bool IsDead => this.LifeState == CharacterLifeState.Dead;
        public bool IsInRebirthProcess => this.IsPreRebirthing || this.IsRebirthing;
        public bool IsIncapacitated => !this.IsAlive || this.IsRebirthRefreshInProgress;
        public bool HasRebirthReceivingProtection => this.IsRebirthing || this.IsRebirthRefreshInProgress;

        //  4. Character Faction
        public CharacterFaction CharacterFaction => this.CharacterRootController != null
            ? this.CharacterRootController.Faction
            : default;

        //  5. Status Effect Stat Periodic
        public override StatusEffectStatPeriodicTarget Target => StatusEffectStatPeriodicTarget.HP;

        // --- Events ---
        public event Action<int> OnDamageTaken;
        public event Action<int> OnHealed;

        public event Action<CharacterLifeState> OnLifeStateChanged;
        public event Action<CharacterDeathCauseEntry> OnDeath;

        public event Action<int, int> OnVirtualHPChanged;

        // --- Public APIs ---
        //  1. Damage
        public void TakeDamage(int damageAmount, CharacterDeathCauseEntry deathCause)
        {
            this.DamageHandler?.TakeDamage(damageAmount, deathCause);
        }

        //  2. Healing
        public void Heal(int healAmount)
        {
            if (this.IsIncapacitated || this.IsDeathDisabled) return;

            if (healAmount <= 0) return;

            int previousValue = this.CurrentValue;

            this.Restore(healAmount);

            int actualRestoration = this.CurrentValue - previousValue;

            if (actualRestoration > 0)
            {
                this.OnHealed?.Invoke(actualRestoration);
            }
        }

        public override void Restore(int amount)
        {
            if (this.IsIncapacitated) return;

            base.Restore(amount);
        }

        //  3. Direct Value Setter
        public override void SetCurrentValue(int amount)
        {
            if (this.IsIncapacitated) return;

            if (amount <= 0)
            {
                this.Kill(CharacterDeathCauseGenerationUtility.Unknown("Direct HP depletion"));
                return;
            }

            base.SetCurrentValue(amount);
        }

        //  4. Explicit Kill
        public void Kill(CharacterDeathCauseEntry deathCause)
        {
            this.LifeStateHandler?.Kill(deathCause);
        }

        //  5. HP Cost
        public override bool CanSpendEffectiveCost(int effectiveCostValue)
        {
            if (!this.IsAlive) return false;

            return base.CanSpendEffectiveCost(effectiveCostValue);
        }

        public bool TrySpendCost(int baseCostValue, CharacterDeathCauseEntry deathCause)
        {
            if (!this.IsAlive || this.IsDeathDisabled) return false;

            if (baseCostValue < 0) return false;

            int effectiveCostValue = this.ComputeEffectiveCostValue(baseCostValue);

            if (!this.CanSpendEffectiveCost(effectiveCostValue)) return false;

            if (effectiveCostValue == 0) return true;

            if (this.DamageHandler == null) return false;

            // Explicit-cause HP self-cost.
            this.DamageHandler.ApplySelfCost(effectiveCostValue, deathCause);

            return true;
        }

        //  6. Virtual HP
        public void SetVirtualHPGranted(int grantedMaxVirtualHP)
        {
            this.VirtualHPHandler?.SetVirtualHPGranted(grantedMaxVirtualHP);
        }

        public void RestoreVirtualHP(int amount)
        {
            this.VirtualHPHandler?.RestoreVirtualHP(amount);
        }

        //  7. Status Effect Stat Modifiers
        public override void SetStatusEffectStatModifierMultiplier(StatusEffectStatModifierTarget target, float multiplier)
        {
            switch (target)
            {
                case StatusEffectStatModifierTarget.DamageReceived:
                    this.DamageReceivedMultiplier = multiplier;
                    break;

                case StatusEffectStatModifierTarget.HPCost:
                    this.CostMultiplier = multiplier;
                    break;
            }
        }

        public override void SetStatusEffectStatModifierAdditiveFlat(StatusEffectStatModifierTarget target, float additiveFlat)
        {
            switch (target)
            {
                case StatusEffectStatModifierTarget.DamageReceived:
                    this.DamageReceivedAdditiveFlat = additiveFlat;
                    break;

                case StatusEffectStatModifierTarget.HPCost:
                    this.CostAdditiveFlat = additiveFlat;
                    break;
            }
        }

        //  8. Character Refresh
        public override void RefreshPoolAfterPlace(CharacterRefreshContext context)
        {
            this.SetLifeStateWithoutNotification(CharacterLifeState.Alive);

            this.SetLastDeathCause(null);

            this.SetVirtualHPValuesWithoutNotification(0, 0);

            base.RefreshPoolAfterPlace(context);

            this.PublishVirtualHPChanged();

            // The Rebirth Controller publishes the final Alive notification after all character systems are refreshed.
            if (!this.IsRebirthRefreshInProgress)
            {
                this.PublishLifeStateChanged();
            }
        }

        // --- Internal APIs ---
        //  1. Resource Cost Finalization
        internal override void CompleteEffectiveCost(int effectiveCostValue)
        {
            if (effectiveCostValue <= 0) return;

            CharacterDeathCauseEntry deathCause = CharacterDeathCauseGenerationUtility.Self(this.CharacterRootController, this.gameObject, "HP self-cost");

            this.CompleteSelfCost(deathCause);
        }

        internal void CompleteSelfCost(CharacterDeathCauseEntry deathCause)
        {
            CharacterHPDepletionResult result = this.ResolveHPDepletion(deathCause, "HP self-cost", allowRebirth: false);

            this.PublishValueChanged();

            if (result == CharacterHPDepletionResult.None && this.IsAlive)
            {
                this.VisualController?.PlaySelfCostSequence(false);
            }
            else if (result == CharacterHPDepletionResult.DeathConfirmed && this.IsDead)
            {
                this.VisualController?.PlaySelfCostSequence(true);
            }
        }

        //  2. Life State Delegation
        internal CharacterHPDepletionResult ResolveHPDepletion(CharacterDeathCauseEntry deathCause, string fallbackReason, bool allowRebirth)
        {
            if (this.LifeStateHandler == null) return CharacterHPDepletionResult.None;

            return this.LifeStateHandler.ResolveHPDepletion(deathCause, fallbackReason, allowRebirth);
        }

        internal bool TryEnterRebirth()
        {
            return this.LifeStateHandler != null && this.LifeStateHandler.TryEnterRebirth();
        }

        //  3. Raw HP State
        internal bool SetRealHPWithoutNotification(int amount)
        {
            return this.SetRawCurrentValueWithoutNotification(amount);
        }

        internal void PublishRealHPChanged()
        {
            this.PublishValueChanged();
        }

        //  4. Virtual HP State
        internal void SetVirtualHPValuesWithoutNotification(int currentVirtualHP, int maxVirtualHP)
        {
            this.MaxVirtualHP = maxVirtualHP;
            this.CurrentVirtualHP = currentVirtualHP;
        }

        internal int AbsorbDamageWithVirtualHP(int damageAmount)
        {
            return this.VirtualHPHandler != null
                ? this.VirtualHPHandler.AbsorbDamageWithoutNotification(damageAmount)
                : damageAmount;
        }

        internal void PublishVirtualHPChanged()
        {
            this.OnVirtualHPChanged?.Invoke(this.CurrentVirtualHP, this.MaxVirtualHP);
        }

        //  5. Life State
        internal void SetLifeStateWithoutNotification(CharacterLifeState lifeState)
        {
            _lifeState = lifeState;
        }

        internal void SetLastDeathCause(CharacterDeathCauseEntry deathCause)
        {
            _lastDeathCause = deathCause;
        }

        internal void PublishLifeStateChanged()
        {
            this.OnLifeStateChanged?.Invoke(this.LifeState);
        }

        internal void PublishDeath(CharacterDeathCauseEntry deathCause)
        {
            this.OnDeath?.Invoke(deathCause);
        }

        //  6. Damage Events and Presentation
        internal void PublishDamageTaken(int damageAmount)
        {
            if (damageAmount <= 0) return;

            this.OnDamageTaken?.Invoke(damageAmount);
        }

        internal void PlayDamageSequence(CharacterHPDepletionResult result)
        {
            switch (result)
            {
                case CharacterHPDepletionResult.None:
                    if (!this.IsIncapacitated)
                    {
                        this.VisualController?.PlayHitSequence(shouldPlayDieAfterHit: false);
                    }

                    break;

                case CharacterHPDepletionResult.PreRebirthStarted:
                    // Rebirth presentation is handled separately.
                    break;

                case CharacterHPDepletionResult.DeathConfirmed:
                    if (this.IsDead)
                    {
                        this.VisualController?.PlayHitSequence(shouldPlayDieAfterHit: true);
                    }

                    break;
            }
        }

        //  7. Refresh protection
        internal bool TryBeginRebirthRefresh()
        {
            if (!this.IsRebirthing) return false;

            if (this.IsDeathDisabled) return false;

            if (this.IsRebirthRefreshInProgress) return false;

            _isRebirthRefreshInProgress = true;

            return true;
        }

        internal void EndRebirthRefresh()
        {
            _isRebirthRefreshInProgress = false;
        }

        // --- Helpers ---
        //  1. Max HP Changes
        protected override int ResolveCurrentValueAfterMaxChange(int previousCurrentValue, int newCurrentValue)
        {
            if (this.IsAlive && previousCurrentValue > 0) return Mathf.Max(1, newCurrentValue);

            return newCurrentValue;
        }

        protected override void OnMaxValueChanged()
        {
            base.OnMaxValueChanged();

            this.VirtualHPHandler?.ClampVirtualHPToMaxHP();
        }

        //  2. Periodic Status Effects
        protected override void ApplyStatPeriodicTick(StatusEffectStatPeriodicContributionEntry periodic, int tickAmount, RuntimeStatusEffect sourceStatusEffect)
        {
            if (periodic == null || tickAmount <= 0) return;
            if (this.IsDead || this.IsDeathDisabled) return;
            if (periodic.Target != StatusEffectStatPeriodicTarget.HP) return;

            switch (periodic.Method)
            {
                case StatusEffectStatPeriodicMethodType.Damage:

                    this.DamageHandler?.ApplyPeriodicDamage(tickAmount, periodic.TreatHPDamageAsTrueDamage, periodic.TrueDamageBypassVirtualHP, sourceStatusEffect);
                    break;

                case StatusEffectStatPeriodicMethodType.Drain:

                    this.DamageHandler?.ApplyPeriodicDamage( tickAmount, treatAsTrueDamage: false, bypassVirtualHP: true, sourceStatusEffect: sourceStatusEffect);
                    break;

                case StatusEffectStatPeriodicMethodType.Heal:
                case StatusEffectStatPeriodicMethodType.Restore:

                    this.Heal(tickAmount);
                    break;
            }
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.DamageHandler      == null) _damageHandler     = this.GetComponent<HPDamageHandler>();
            if (this.VirtualHPHandler   == null) _virtualHPHandler  = this.GetComponent<HPVirtualHPHandler>();
            if (this.LifeStateHandler   == null) _lifeStateHandler  = this.GetComponent<HPLifeStateHandler>();
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.DamageHandler      == null) Debug.LogError($"[{this.BrainBehaviour.CharacterName}.{nameof(HPController)}] Missing {nameof(HPDamageHandler)}.", this);
            if (this.VirtualHPHandler   == null) Debug.LogError($"[{this.BrainBehaviour.CharacterName}.{nameof(HPController)}] Missing {nameof(HPVirtualHPHandler)}.", this);
            if (this.LifeStateHandler   == null) Debug.LogError($"[{this.BrainBehaviour.CharacterName}.{nameof(HPController)}] Missing {nameof(HPLifeStateHandler)}.", this);
        }
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            this.DamageHandler?.Bind(this);
            this.VirtualHPHandler?.Bind(this);
            this.LifeStateHandler?.Bind(this);
        }
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            _lifeState = CharacterLifeState.Alive;
            _lastDeathCause = null;

            _isRebirthRefreshInProgress = false;

            _maxVirtualHP = Mathf.Clamp(_maxVirtualHP, 0, this.MaxValue);
            _currentVirtualHP = Mathf.Clamp(_currentVirtualHP, 0, _maxVirtualHP);
        }
        protected override void InitializePregameplayState()
        {
            base.InitializePregameplayState();

            this.PublishVirtualHPChanged();
        }
        protected override void UnbindInternalReferences()
        {
            this.LifeStateHandler?.Unbind(this);
            this.VirtualHPHandler?.Unbind(this);
            this.DamageHandler?.Unbind(this);

            base.UnbindInternalReferences();
        }
    }
}