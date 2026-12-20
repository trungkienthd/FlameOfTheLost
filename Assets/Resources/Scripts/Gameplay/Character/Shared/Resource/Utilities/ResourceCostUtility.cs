using UnityEngine;

namespace FlameOfTheLost
{
    public static class ResourceCostUtility
    {
        // --- Public APIs ---
        //  1. Cost Gate
        public static ResourceGateResponseRecord Check(ICharacterResourcesGateContext context, ResourceCostEntry resourceCost)
        {
            if (context == null || context.HP == null || context.FP == null || context.Stamina == null)
            {
                return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.Unknown);
            }

            if (context.HP.IsDead || context.HP.IsDeathDisabled)
            {
                return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.CharacterIsDead);
            }

            if (context.HP.IsIncapacitated)
            {
                return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.CharacterIsIncapacitated);
            }

            RuntimeResourceCost runtimeCost = ResourceCostUtility.GetEffectiveRuntimeResourceCost(context, resourceCost);

            // Silence Gate
            if (runtimeCost.IsSilencedBlocked && context.FP.IsSilenced)
            {
                return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.Silenced, runtimeCost);
            }

            // Stamina Gate
            if (runtimeCost.StaminaCost > 0)
            {
                if (context.Stamina.CurrentValue < runtimeCost.StaminaCost)
                {
                    return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.NotEnoughStamina, runtimeCost);
                }

                if (!context.Stamina.CanSpendEffectiveCost(runtimeCost.StaminaCost))
                {
                    return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.ReserveWouldBreakMinStamina, runtimeCost);
                }
            }

            // FP Gate
            if (runtimeCost.FPCost > 0)
            {
                if (!context.FP.CanSpendEffectiveCost(runtimeCost.FPCost))
                {
                    return GetRejectedGateResponse(GateRejectType.NotEnoughFP, runtimeCost);
                }
            }

            // HP Gate
            if (runtimeCost.HPCost > 0)
            {
                if (!context.HP.CanSpendEffectiveCost(runtimeCost.HPCost))
                {
                    return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.NotEnoughHP, runtimeCost);
                }

                int hpAfterCost = context.HP.CurrentValue - runtimeCost.HPCost;

                if (hpAfterCost <= 0 && !runtimeCost.AllowSelfKillWithHPCost)
                {
                    return ResourceCostUtility.GetRejectedGateResponse(GateRejectType.WouldSelfKill, runtimeCost);
                }
            }

            return ResourceCostUtility.GetAcceptedGateResponse(runtimeCost);
        }

        //  2. Effective Runtime Cost
        public static RuntimeResourceCost GetEffectiveRuntimeResourceCost(ICharacterResourcesGateContext context, ResourceCostEntry baseCost)
        {
            RuntimeResourceCost runtimeCost = ResourceCostUtility.GetRuntimeResourceCost(baseCost, context.HP.MaxValue,context.FP.MaxValue, context.Stamina.MaxValue);

            runtimeCost.HPCost      = context.HP.ComputeEffectiveCostValue(runtimeCost.HPCost);
            runtimeCost.FPCost      = context.FP.ComputeEffectiveCostValue(runtimeCost.FPCost);
            runtimeCost.StaminaCost = context.Stamina.ComputeEffectiveCostValue(runtimeCost.StaminaCost);

            return runtimeCost;
        }

        //  3. Resolve Authoring-Time Cost: Converts flat and percentage costs before modifiers.
        public static RuntimeResourceCost GetRuntimeResourceCost(ResourceCostEntry baseCost, int maxHP, int maxFP, int maxStamina)
        {
            int hpFromPercent       = Mathf.CeilToInt(Mathf.Max(0f, baseCost.HPPercentOfMaxCost)        * maxHP);
            int fpFromPercent       = Mathf.CeilToInt(Mathf.Max(0f, baseCost.FPPercentOfMaxCost)        * maxFP);
            int staminaFromPercent  = Mathf.CeilToInt(Mathf.Max(0f, baseCost.StaminaPercentOfMaxCost)   * maxStamina);

            return new RuntimeResourceCost
            {
                HPCost      = Mathf.Clamp(baseCost.HPFlatCost       + hpFromPercent, 0,         maxHP),
                FPCost      = Mathf.Clamp(baseCost.FPFlatCost       + fpFromPercent, 0,         maxFP),
                StaminaCost = Mathf.Clamp(baseCost.StaminaFlatCost  + staminaFromPercent, 0,    maxStamina),

                CostTriggerType = baseCost.CostTriggerType,
                IsSilencedBlocked = baseCost.IsSilenceBlocked,
                AllowSelfKillWithHPCost = baseCost.AllowSelfKillWithHPCost
            };
        }

        //  4. Gate Responses
        public static ResourceGateResponseRecord GetAcceptedGateResponse(RuntimeResourceCost runtimeCost, bool wasPaid = false)
        {
            return new ResourceGateResponseRecord
            {
                IsAccepted = true,
                RejectType = GateRejectType.None,
                RuntimeCost = runtimeCost,
                WasPaid = wasPaid
            };
        }
        public static ResourceGateResponseRecord GetRejectedGateResponse(GateRejectType rejectType, RuntimeResourceCost runtimeCost = default, bool wasPaid = false)
        {
            return new ResourceGateResponseRecord
            {
                IsAccepted = false,
                RejectType = rejectType,
                RuntimeCost = runtimeCost,
                WasPaid = wasPaid
            };
        }
    }
}