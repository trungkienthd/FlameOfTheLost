using UnityEngine;

namespace FlameOfTheLost
{
    public sealed class StatusEffectApplicationHandler : StatusEffectSubBehaviourBase
    {
        // --- Internal APIs ---
        // 1. Apply or Refresh Status Effect
        internal RuntimeStatusEffect Apply(StatusEffectProfile profile, GameObject source, float potency)
        {
            if (!this.EnsureBound()) return null;
            if (profile == null) return null;

            RuntimeStatusEffect existing = this.StatusEffectController.FindActive(profile.Id, source);

            // Existing effect from the same source.
            if (existing != null)
            {
                int previousStacks = existing.CurrentStacks;
                float previousPotency = existing.Potency;
                float previousDuration = existing.RemainingDuration;

                this.Refresh(existing, potency);

                if (previousStacks != existing.CurrentStacks || previousPotency != existing.Potency || previousDuration != existing.RemainingDuration)
                {
                    this.StatusEffectController.MarkRuntimeValuesChanged();
                }

                return existing;
            }

            // New effect.
            return this.StatusEffectController.CreateRuntimeEffect(profile, source, potency);
        }

        // 2. Initial Status Effects
        internal void ApplyInitialStatusEffects()
        {
            if (!this.EnsureBound()) return;
            if (this.Config == null) return;
            if (this.CharacterRootController == null) return;

            var entries = this.Config.InitialStatusEffects;
            if (entries == null) return;

            GameObject source = this.CharacterRootController.CharacterRoot;

            foreach (var entry in entries)
            {
                if (this.StatusEffectController.IsDeathDisabled) return;

                if (entry == null || !entry.IsValid) continue;

                // Avoid duplicate initial effects from the same character.
                if (this.StatusEffectController.FindActive(entry.StatusEffect.Id, source) != null) continue;

                if (entry.Chance < 1f && Random.value >= entry.Chance) continue;

                this.StatusEffectController.ApplyInitialStatusEffect(entry.StatusEffect, source, entry.Potency);
            }
        }

        // --- Helpers ---
        private void Refresh(RuntimeStatusEffect effect, float potency)
        {
            StatusEffectProfile profile = effect.Profile;

            potency = Mathf.Max(0f, potency);

            switch (profile.DurationRefreshType)
            {
                case StatusEffectDurationRefreshType.Extend:
                    {
                        effect.CurrentStacks = Mathf.Clamp(effect.CurrentStacks + 1, 1, profile.MaxStacks);

                        if (effect.IsTimed)
                        {
                            float maxDuration = profile.Duration * profile.MaxStacks;

                            effect.RemainingDuration = Mathf.Clamp(effect.RemainingDuration + profile.Duration, 0f, maxDuration);
                        }

                        break;
                    }

                case StatusEffectDurationRefreshType.Refresh:
                    {
                        effect.ResetDuration();

                        break;
                    }

                case StatusEffectDurationRefreshType.Remain:
                    {
                        if (potency > effect.Potency)
                        {
                            effect.Potency = potency;

                            effect.ResetDuration();
                        }

                        break;
                    }
            }
        }
    }
}