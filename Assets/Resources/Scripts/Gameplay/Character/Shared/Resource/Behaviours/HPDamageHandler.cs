using UnityEngine;

namespace FlameOfTheLost
{
    [DisallowMultipleComponent]
    public class HPDamageHandler : HPSubBehaviourBase
    {
        // --- Public APIs ---
        //  1. Normal External Damage
        public void TakeDamage(int damageAmount, CharacterDeathCauseEntry deathCause)
        {
            if (!this.EnsureBound()) return;
            if (this.HPController.IsDead) return;
            if (this.HPController.IsDeathDisabled) return;

            int effectiveDamage = this.ComputeEffectiveDamageReceived(damageAmount);
            if (effectiveDamage <= 0) return;

            this.ApplyExternalHPDamage(effectiveDamage, bypassVirtualHP: false, deathCause: deathCause, fallbackReason: "External damage");
        }

        //  2. Periodic Damage
        public void ApplyPeriodicDamage(int damageAmount, bool treatAsTrueDamage, bool bypassVirtualHP, RuntimeStatusEffect sourceStatusEffect)
        {
            if (!this.EnsureBound()) return;
            if (this.HPController.IsDead) return;
            if (this.HPController.IsDeathDisabled) return;
            if (damageAmount <= 0) return;

            CharacterDeathCauseEntry deathCause = this.CreateDeathCauseFromStatusEffectSource(sourceStatusEffect);

            // Non-true periodic damage follows HP self-cost policy.
            if (!treatAsTrueDamage)
            {
                if (!this.HPController.IsAlive) return;

                int effectiveCost = this.HPController.ComputeEffectiveCostValue(damageAmount);

                // Periodic drain is not an affordability-gated skill.
                this.ApplySelfCost(effectiveCost, deathCause);

                return;
            }

            // True damage bypasses DamageReceived modifiers.
            this.ApplyExternalHPDamage(damageAmount, bypassVirtualHP, deathCause, "Status effect periodic damage");
        }

        // --- Internal APIs ---
        internal void ApplySelfCost(int effectiveCost, CharacterDeathCauseEntry deathCause)
        {
            if (!this.EnsureBound()) return;
            if (!this.HPController.IsAlive) return;
            if (this.HPController.IsDeathDisabled) return;
            if (effectiveCost <= 0) return;

            this.HPController.SetRealHPWithoutNotification(this.HPController.CurrentValue - effectiveCost);

            this.HPController.CompleteSelfCost(deathCause);
        }

        // --- Helpers ---
        //  1. Damage Received Modifiers
        private int ComputeEffectiveDamageReceived(int baseDamage)
        {
            if (baseDamage <= 0) return 0;

            float rawDamage = baseDamage * this.HPController.DamageReceivedMultiplier + this.HPController.DamageReceivedAdditiveFlat;

            return Mathf.Max(0, Mathf.CeilToInt(rawDamage));
        }

        //  2. External Damage Application
        private void ApplyExternalHPDamage(int effectiveDamage, bool bypassVirtualHP, CharacterDeathCauseEntry deathCause, string fallbackReason)
        {
            if (this.HPController.IsDead) return;
            if (this.HPController.IsDeathDisabled) return;
            if (effectiveDamage <= 0) return;

            // External damage during Rebirth confirms permanent death.
            if (this.HPController.IsRebirthing)
            {
                this.HPController.Kill(deathCause ?? CharacterDeathCauseGenerationUtility.Unknown("Rebirth interrupted: " + fallbackReason));

                return;
            }

            int previousVirtualHP = this.HPController.CurrentVirtualHP;

            int remainingDamage = effectiveDamage;

            // a. Absorb damage using Virtual HP.
            if (!bypassVirtualHP)
            {
                remainingDamage = this.HPController.AbsorbDamageWithVirtualHP(remainingDamage);
            }

            bool virtualHPChanged = previousVirtualHP != this.HPController.CurrentVirtualHP;

            // b. Apply real HP damage.
            bool realHPChanged = false;

            if (remainingDamage > 0)
            {
                realHPChanged = this.HPController.SetRealHPWithoutNotification(this.HPController.CurrentValue - remainingDamage);
            }

            // c. Resolve HP depletion before publishing notifications.
            CharacterHPDepletionResult result = this.HPController.ResolveHPDepletion(deathCause, fallbackReason, allowRebirth: true);

            // d. Publish resource changes.
            if (virtualHPChanged) this.HPController.PublishVirtualHPChanged();

            if (realHPChanged)
            {
                this.HPController.PublishRealHPChanged();

                this.HPController.PublishDamageTaken(remainingDamage);
            }

            // e. Resolve visual presentation.
            this.HPController.PlayDamageSequence(result);
        }

        //  3. Status Effect Death Cause
        private CharacterDeathCauseEntry CreateDeathCauseFromStatusEffectSource(RuntimeStatusEffect source)
        {
            GameObject sourceObject = source != null
                ? source.Source
                : null;

            CharacterRootController sourceCharacter = sourceObject != null
                ? sourceObject.GetComponentInParent<CharacterRootController>()
                : null;

            return CharacterDeathCauseGenerationUtility.FromDamageSource
            (
                victim:             this.CharacterRootController,
                sourceCharacter:    sourceCharacter,
                sourceObject:       sourceObject,
                reason:             source?.Profile != null ? $"Status effect: {source.Profile.name}" : "Status effect periodic"
            );
        }
    }
}