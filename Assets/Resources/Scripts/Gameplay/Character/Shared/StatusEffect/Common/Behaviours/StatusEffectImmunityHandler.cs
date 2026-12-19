namespace FlameOfTheLost
{
    public sealed class StatusEffectImmunityHandler : StatusEffectSubBehaviourBase
    {
        // --- Internal APIs ---
        // 1. Application Eligibility
        internal bool CanApply(StatusEffectProfile profile)
        {
            if (!this.EnsureBound()) return false;
            if (profile == null) return false;

            // Immunity providers are always allowed.
            if (StatusEffectImmunityHandler.IsImmunityProvider(profile)) return true;

            this.ReadImmunities(out bool ignoreAll, out bool ignoreDebuff, out bool ignoreBuff);

            return !StatusEffectImmunityHandler.IsBlocked(profile, ignoreAll, ignoreDebuff, ignoreBuff);
        }

        // 2. Purge Prohibited Status Effects
        internal void PurgeBlockedEffects()
        {
            if (!this.EnsureBound()) return;

            this.ReadImmunities(out bool ignoreAll, out bool ignoreDebuff, out bool ignoreBuff);

            if (!ignoreAll && !ignoreDebuff && !ignoreBuff) return;

            for (int i = this.RuntimeStatusEffects.Count - 1; i >= 0; --i)
            {
                RuntimeStatusEffect effect = this.RuntimeStatusEffects[i];
                if (effect == null || effect.Profile == null)
                {
                    this.StatusEffectController.RemoveRuntimeEffectAt(i);
                    continue;
                }

                // Immunity providers are never purged by immunity rules.
                if (StatusEffectImmunityHandler.IsImmunityProvider(effect.Profile)) continue;

                if (StatusEffectImmunityHandler.IsBlocked(effect.Profile, ignoreAll, ignoreDebuff, ignoreBuff))
                {
                    this.StatusEffectController.RemoveRuntimeEffectAt(i);
                }
            }
        }

        // --- Helpers ---
        // 1. Read Active Immunity Flags
        private void ReadImmunities(out bool ignoreAll, out bool ignoreDebuff, out bool ignoreBuff)
        {
            ignoreAll = false;
            ignoreDebuff = false;
            ignoreBuff = false;

            foreach (var effect in this.RuntimeStatusEffects)
            {
                if (effect == null || !effect.IsActive) continue;

                ignoreAll       |= StatusEffectImmunityHandler.HasFlag(effect.Profile, StatusEffectFlagTarget.IgnoreAllStatusEffects);
                ignoreDebuff    |= StatusEffectImmunityHandler.HasFlag(effect.Profile, StatusEffectFlagTarget.IgnoreDebuffStatusEffects);
                ignoreBuff      |= StatusEffectImmunityHandler.HasFlag(effect.Profile, StatusEffectFlagTarget.IgnoreBuffStatusEffects);
            }
        }

        // 2. Immunity Evaluation
        private static bool IsBlocked(StatusEffectProfile profile, bool ignoreAll, bool ignoreDebuff, bool ignoreBuff)
        {
            if (ignoreAll) return true;

            if (ignoreDebuff    && (profile.Affinity == StatusEffectAffinityType.Debuff || profile.Affinity == StatusEffectAffinityType.Mixed)) return true;
            if (ignoreBuff      && (profile.Affinity == StatusEffectAffinityType.Buff   || profile.Affinity == StatusEffectAffinityType.Mixed)) return true;

            return false;
        }

        private static bool IsImmunityProvider(StatusEffectProfile profile)
        {
            return StatusEffectImmunityHandler.HasFlag(profile, StatusEffectFlagTarget.IgnoreAllStatusEffects)      ||
                   StatusEffectImmunityHandler.HasFlag(profile, StatusEffectFlagTarget.IgnoreDebuffStatusEffects)   ||
                   StatusEffectImmunityHandler.HasFlag(profile, StatusEffectFlagTarget.IgnoreBuffStatusEffects);
        }

        private static bool HasFlag(StatusEffectProfile profile, StatusEffectFlagTarget target)
        {
            if (profile == null || profile.Flags == null) return false;

            foreach (var entry in profile.Flags)
            {
                if (entry == null) continue;
                if (!entry.IsEnabled) continue;
                if (entry.Flag != target) continue;

                return true;
            }

            return false;
        }
    }
}