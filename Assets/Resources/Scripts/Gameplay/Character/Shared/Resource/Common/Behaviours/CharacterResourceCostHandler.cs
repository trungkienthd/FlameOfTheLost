using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [DisallowMultipleComponent]
    public class CharacterResourceCostHandler : CharacterResourcesSubBehaviourBase
    {
        // --- References ---
        private HPController HP             => this.ResourcesController?.HP;
        private FPController FP             => this.ResourcesController?.FP;
        private StaminaController Stamina   => this.ResourcesController?.Stamina;

        // --- Runtime ---
        //  1. Resource Reservations
        private int _nextReservationID = 1;

        private readonly Dictionary<int, ResourceReservationRecord> _reservations = new(32);
        public IReadOnlyDictionary<int, ResourceReservationRecord> ReservationRecords => _reservations;

        //  2. Transaction State
        private bool _isPayingCost;

        // --- Public APIs ---
        //  1. Resource Cost Checking
        public ResourceGateResponseRecord CheckCost(ResourceCostEntry baseCost)
        {
            if (!this.EnsureBound())
            {
                return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.Unknown);
            }

            if (this.ResourcesController.IsDeathDisabled)
            {
                return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.CharacterIsDead);
            }

            return ResourceCostUtility.Check(this.ResourcesController, baseCost);
        }

        //  2. Resource Cost Payment
        public ResourceGateResponseRecord TryPayCost(ResourceCostEntry baseCost, out int reservationID)
        {
            reservationID = -1;

            if (!this.EnsureBound() || _isPayingCost)
            {
                return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.Unknown);
            }

            _isPayingCost = true;

            try
            {
                return this.PayCostInternal(baseCost, out reservationID);
            }
            finally
            {
                _isPayingCost = false;
            }
        }

        //  3. Reservation Access
        public bool TryGetReservationRecord(int reservationID, out ResourceReservationRecord record)
        {
            return _reservations.TryGetValue(reservationID, out record);
        }

        //  4. Reservation Cancellation
        public bool CancelReservedCost(int reservationID, float refundRatio = 1f)
        {
            if (!this.EnsureBound()) return false;

            if (!this.ReservationRecords.TryGetValue(reservationID, out var record)) return false;

            // Remove before publishing any resource callbacks.
            _reservations.Remove(reservationID);

            if (!this.ResourcesController.IsDeathDisabled && !this.ResourcesController.IsDead)
            {
                this.RefundReservedCost(record, refundRatio);
            }

            return true;
        }

        //  5. Reservation Consumption
        public bool ConsumeReservedCost(int reservationID)
        {
            if (reservationID < 0) return false;

            return _reservations.Remove(reservationID);
        }

        //  6. Reservation Clearing
        public void ClearAllResourceReservations()
        {
            _reservations.Clear();

            // Do not reset reservation IDs.
            // An old handle must not match a new reservation.
        }

        // --- Helpers ---
        //  1. Payment Transaction
        private ResourceGateResponseRecord PayCostInternal(ResourceCostEntry baseCost, out int reservationID)
        {
            reservationID = -1;

            ResourceGateResponseRecord gate = this.CheckCost(baseCost);

            if (!gate.IsAccepted) return gate;

            RuntimeResourceCost runtimeCost = gate.RuntimeCost;

            bool shouldReserve;

            switch (runtimeCost.CostTriggerType)
            {
                case ResourceCostTriggerType.OnAttackStart:
                    shouldReserve = false;
                    break;

                case ResourceCostTriggerType.OnHitConfirmed:
                case ResourceCostTriggerType.OnAttackEnd:
                    shouldReserve = true;
                    break;

                default:
                    return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.Unknown, runtimeCost);
            }

            if (!runtimeCost.HasAnyCost) return gate;

            bool isLethalHPCost = runtimeCost.HPCost > 0 && runtimeCost.HPCost >= this.HP.CurrentValue;

            // Lethal payments will not create reservations.
            if (shouldReserve && !isLethalHPCost && _nextReservationID == int.MaxValue)
            {
                return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.Unknown, runtimeCost);
            }

            if (!this.CanCommitCost(runtimeCost))
            {
                return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.Unknown, runtimeCost);
            }

            // a. Commit all effective deductions without notifications.
            this.CommitCostWithoutNotifications(runtimeCost);

            // b. Create the reservation before publishing callbacks.
            if (shouldReserve && !isLethalHPCost)
            {
                reservationID = this.CreateReservation(runtimeCost);
            }

            // c. Finalize HP transitions and publish pool notifications.
            this.CompleteCost(runtimeCost);

            // d. Validate the resulting character state.
            if (this.ResourcesController.IsDeathDisabled || this.ResourcesController.IsDead)
            {
                this.RemoveReservationWithoutRefund(ref reservationID);

                return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.CharacterIsDead, runtimeCost, wasPaid: true);
            }

            if (this.ResourcesController.IsIncapacitated)
            {
                this.RemoveReservationWithoutRefund(ref reservationID);

                return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.CharacterIsIncapacitated, runtimeCost, wasPaid: true);
            }

            // A refresh or callback may have invalidated the reservation.
            if (reservationID >= 0 && !_reservations.ContainsKey(reservationID))
            {
                reservationID = -1;

                return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.Unknown, runtimeCost, wasPaid: true);
            }

            return ResourceCostUtility.GetAcceptedGateResponse(runtimeCost, wasPaid: true);
        }

        //  2. Validate Effective Deductions
        private bool CanCommitCost(RuntimeResourceCost runtimeCost)
        {
            if (runtimeCost.StaminaCost > 0 && !this.Stamina.CanSpendEffectiveCost(runtimeCost.StaminaCost))    return false;
            if (runtimeCost.FPCost      > 0 && !this.FP.CanSpendEffectiveCost(runtimeCost.FPCost))              return false;
            if (runtimeCost.HPCost      > 0 && !this.HP.CanSpendEffectiveCost(runtimeCost.HPCost))              return false;

            if (!runtimeCost.AllowSelfKillWithHPCost && runtimeCost.HPCost > 0 && runtimeCost.HPCost >= this.HP.CurrentValue) return false;

            return true;
        }

        //  3. Commit Effective Cost
        private void CommitCostWithoutNotifications(RuntimeResourceCost runtimeCost)
        {
            if (runtimeCost.StaminaCost > 0) this.Stamina.CommitEffectiveCostWithoutNotification(runtimeCost.StaminaCost);
            if (runtimeCost.FPCost      > 0) this.FP.CommitEffectiveCostWithoutNotification(runtimeCost.FPCost);
            if (runtimeCost.HPCost      > 0) this.HP.CommitEffectiveCostWithoutNotification(runtimeCost.HPCost);
        }

        private void CompleteCost(RuntimeResourceCost runtimeCost)
        {
            // Resolve HP depletion before secondary resource callbacks.
            if (runtimeCost.HPCost      > 0) this.HP.CompleteEffectiveCost(runtimeCost.HPCost);
            if (runtimeCost.StaminaCost > 0) this.Stamina.CompleteEffectiveCost(runtimeCost.StaminaCost);
            if (runtimeCost.FPCost      > 0) this.FP.CompleteEffectiveCost(runtimeCost.FPCost);
        }

        //  4. Reservation Creation
        private int CreateReservation(RuntimeResourceCost runtimeCost)
        {
            int reservationID = _nextReservationID++;
            var newReservation = new ResourceReservationRecord
            {
                ReservedCost = runtimeCost,
                CreatedFrame = Time.frameCount
            };

            _reservations.Add(reservationID, newReservation);

            return reservationID;
        }

        private void RemoveReservationWithoutRefund(ref int reservationID)
        {
            if (reservationID >= 0) _reservations.Remove(reservationID);

            reservationID = -1;
        }

        //  5. Refund
        private void RefundReservedCost(ResourceReservationRecord reservationRecord, float refundRatio)
        {
            refundRatio = Mathf.Clamp01(refundRatio);

            RuntimeResourceCost reservedCost = reservationRecord.ReservedCost;

            int staminaRefund   = Mathf.RoundToInt(reservedCost.StaminaCost * refundRatio);
            int fpRefund        = Mathf.RoundToInt(reservedCost.FPCost      * refundRatio);
            int hpRefund        = Mathf.RoundToInt(reservedCost.HPCost      * refundRatio);

            if (staminaRefund   > 0) this.Stamina?.Restore(staminaRefund);
            if (fpRefund        > 0) this.FP?.Restore(fpRefund);
            if (hpRefund        > 0) this.HP?.Restore(hpRefund);
        }

        // --- FOTLSubBehaviour Overrides ---
        protected override void OnUnbinding(CharacterResourcesController brainBehaviour)
        {
            this.ClearAllResourceReservations();

            base.OnUnbinding(brainBehaviour);
        }
    }
}