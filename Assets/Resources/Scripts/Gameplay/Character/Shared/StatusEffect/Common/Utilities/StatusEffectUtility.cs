using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public static class StatusEffectUtility
    {
        // --- Stat Modifier Scaling ---
        public static List<StatusEffectStatModifierContributionEntry> BuildScaledContributions(IReadOnlyList<StatusEffectStatModifierContributionEntry> rawStatModifiers, float potency, int stacks)
        {
            if (rawStatModifiers == null)
            {
                return new List<StatusEffectStatModifierContributionEntry>(0);
            }

            float scale = Mathf.Max(0f, potency) * Mathf.Max(1, stacks);

            var scaledModifiers = new List<StatusEffectStatModifierContributionEntry>(rawStatModifiers.Count);

            foreach (var rawModifier in rawStatModifiers)
            {
                if (rawModifier == null)
                    continue;

                float scaledValue = rawModifier.Operation == StatusEffectStatModifierOperationType.Multiply
                    ? StatusEffectUtility.ScaleMultiplier(rawModifier.Value, scale)
                    : StatusEffectUtility.ScaleFlatAdded(rawModifier.Value, scale);

                scaledModifiers.Add
                (
                    new StatusEffectStatModifierContributionEntry
                    {
                        Target = rawModifier.Target,
                        Operation = rawModifier.Operation,
                        Value = scaledValue,
                    }
                );
            }

            return scaledModifiers;
        }

        // --- Stat Periodic Scaling ---
        public static List<StatusEffectStatPeriodicContributionEntry> BuildScaledContributions(IReadOnlyList<StatusEffectStatPeriodicContributionEntry> rawStatPeriodics,float potency, int stacks)
        {
            if (rawStatPeriodics == null || rawStatPeriodics.Count == 0)
            {
                return new List<StatusEffectStatPeriodicContributionEntry>(0);
            }

            float scale = Mathf.Max(0f, potency) * Mathf.Max(1, stacks);

            var scaledPeriodics = new List<StatusEffectStatPeriodicContributionEntry>(rawStatPeriodics.Count);

            foreach (var rawPeriodic in rawStatPeriodics)
            {
                if (rawPeriodic == null || !rawPeriodic.IsEnabled) continue;

                var scaledPeriodic = rawPeriodic.Clone();

                scaledPeriodic.AmountPerSecond = rawPeriodic.AmountPerSecond * scale;

                scaledPeriodics.Add(scaledPeriodic);
            }

            return scaledPeriodics;
        }

        // --- Helpers ---
        private static float ScaleMultiplier(float baseMultiplier, float scale)
        {
            return 1f + ((baseMultiplier - 1f) * scale);
        }

        private static float ScaleFlatAdded(float baseValue, float scale)
        {
            return baseValue * scale;
        }

        public static float ClampMovementSpeedScale(float value, float minScale, float maxScale)
        {
            return Mathf.Clamp(value, minScale, maxScale);
        }
    }
}