using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HPController))]
    [RequireComponent(typeof(FPController))]
    [RequireComponent(typeof(StaminaController))]
    [RequireComponent(typeof(CharacterResourceCostHandler))]
    public class CharacterResourcesController : CharacterBehaviourBase,
        ICharacterResourcesGateContext,
        ICharacterRefreshable,
        ICharacterDeathDisableable
    {
        // --- References ---
        //  1. Resource Pools
        [Header("References - Resource Pools")]
        [SerializeField] private HPController       _hpController;
        [SerializeField] private FPController       _fpController;
        [SerializeField] private StaminaController  _staminaController;
        public HPController HP              => _hpController;
        public FPController FP              => _fpController;
        public StaminaController Stamina    => _staminaController;

        //  2. Sub-Behaviours
        [Header("References - Sub-Behaviours")]
        [SerializeField] private CharacterResourceCostHandler _costHandler;
        private CharacterResourceCostHandler CostHandler => _costHandler;

        // --- Runtime ---
        //  1. Character Life State
        public CharacterLifeState LifeState => this.HP != null
            ? this.HP.LifeState
            : CharacterLifeState.Dead;

        public bool IsAlive                         => this.HP != null && this.HP.IsAlive;
        public bool IsPreRebirthing                 => this.HP != null && this.HP.IsPreRebirthing;
        public bool IsRebirthing                    => this.HP != null && this.HP.IsRebirthing;
        public bool IsInRebirthProcess              => this.HP != null && this.HP.IsInRebirthProcess;
        public bool IsDead                          => this.HP != null && this.HP.IsDead;
        public bool IsIncapacitated                 => this.HP != null && this.HP.IsIncapacitated;
        public bool HasRebirthReceivingProtection   => this.HP != null && this.HP.HasRebirthReceivingProtection;

        //  2. Death Disable State
        [Header("Runtime - Death Disable")]
        [SerializeField] private bool _isDeathDisabled;
        public bool IsDeathDisabled
        {
            get => _isDeathDisabled;
            private set => _isDeathDisabled = value;
        }

        // --- Public APIs ---
        //  1. Resource Cost Checking
        public ResourceGateResponseRecord CheckCost(ResourceCostEntry baseCost)
        {
            if (this.CostHandler == null)
            {
                return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.Unknown);
            }

            return this.CostHandler.CheckCost(baseCost);
        }

        //  2. Resource Payment
        public ResourceGateResponseRecord TryPayCost(ResourceCostEntry baseCost, out int reservationID)
        {
            reservationID = -1;

            if (this.CostHandler == null)
            {
                return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.Unknown);
            }

            return this.CostHandler.TryPayCost(baseCost, out reservationID);
        }

        public ResourceGateResponseRecord TryPayCost(ResourceCostEntry baseCost)
        {
            return this.TryPayCost(baseCost, out _);
        }

        //  3. Resource Reservations
        public IReadOnlyDictionary<int, ResourceReservationRecord> ReservationRecords => this.CostHandler?.ReservationRecords;

        public bool TryGetReservationRecord(int reservationID, out ResourceReservationRecord record)
        {
            record = default;

            return this.CostHandler != null && this.CostHandler.TryGetReservationRecord(reservationID, out record);
        }

        public bool CancelReservedCost(int reservationID, float refundRatio = 1f)
        {
            return this.CostHandler != null && this.CostHandler.CancelReservedCost(reservationID, refundRatio);
        }

        public bool ConsumeReservedCost(int reservationID)
        {
            return this.CostHandler != null && this.CostHandler.ConsumeReservedCost(reservationID);
        }

        //  4. ICharacterRefreshable Implementation
        public int RefreshmentConfigurePriority => 10;
        public void RefreshCharacter(CharacterRefreshContext context)
        {
            this.IsDeathDisabled = false;

            this.CostHandler?.ClearAllResourceReservations();

            this.HP?.RefreshPoolAfterPlace(context);
            this.FP?.RefreshPoolAfterPlace(context);
            this.Stamina?.RefreshPoolAfterPlace(context);
        }

        //  5. ICharacterDeathDisableable Implementation
        public int DeathDisablePriority => 60;
        public void DisableAfterCharacterDeath(CharacterDeathContext context)
        {
            this.IsDeathDisabled = true;

            // Permanently dead characters do not receive refunds.
            this.CostHandler?.ClearAllResourceReservations();

            this.HP?.DisableResourcePoolAfterCharacterDeath(context);
            this.FP?.DisableResourcePoolAfterCharacterDeath(context);
            this.Stamina?.DisableResourcePoolAfterCharacterDeath(context);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.HP         == null) _hpController      = this.GetComponent<HPController>();
            if (this.FP         == null) _fpController      = this.GetComponent<FPController>();
            if (this.Stamina    == null) _staminaController = this.GetComponent<StaminaController>();

            if (this.CostHandler == null) _costHandler = this.GetComponent<CharacterResourceCostHandler>();
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.HP         == null) Debug.LogError($"[{this.CharacterName}.{nameof(CharacterResourcesController)}] Missing {nameof(HPController)}.",       this);
            if (this.FP         == null) Debug.LogError($"[{this.CharacterName}.{nameof(CharacterResourcesController)}] Missing {nameof(FPController)}.",       this);
            if (this.Stamina    == null) Debug.LogError($"[{this.CharacterName}.{nameof(CharacterResourcesController)}] Missing {nameof(StaminaController)}.",  this);

            if (this.CostHandler == null) Debug.LogError($"[{this.CharacterName}] Missing CharacterResourceCostHandler.", this);
        }
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            this.HP?.Bind(this);
            this.FP?.Bind(this);
            this.Stamina?.Bind(this);

            this.CostHandler?.Bind(this);
        }
        protected override void UnbindInternalReferences()
        {
            this.CostHandler?.Unbind(this);

            this.Stamina?.Unbind(this);
            this.FP?.Unbind(this);
            this.HP?.Unbind(this);

            base.UnbindInternalReferences();
        }
    }
}