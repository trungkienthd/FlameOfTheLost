using UnityEngine;

namespace FlameOfTheLost
{
    [DisallowMultipleComponent]
    public class HPDamageHandler : HPSubBehaviourBase
    {
        // --- Public APIs ---
        // 1. Normal External Damage
        public void TakeDamage(int damageAmount, CharacterDeathCauseEntry deathCause)
        {
            if (!this.EnsureBound()) return;

            if (this.IsDamageBlocked()) return;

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

        // 2. Periodic Damage
        public void ApplyPeriodicDamage(int damageAmount, bool treatAsTrueDamage, bool bypassVirtualHP, RuntimeStatusEffect sourceStatusEffect)
        {
            if (!this.EnsureBound()) return;

            if (this.IsDamageBlocked()) return;

            if (damageAmount <= 0) return;

            CharacterDeathCauseEntry deathCause = this.CreateDeathCauseFromStatusEffectSource(sourceStatusEffect);

            if (!treatAsTrueDamage)
            {
                // Preserve the existing HP-cost scaling rules, but allow periodic HP damage to interrupt Pre-Rebirth or initiate Rebirth on depletion.
                int effectiveCost = this.HPController.ComputeEffectiveCostValue(damageAmount);

                this.ApplyExternalHPDamage
                (
                    effectiveCost,
                    bypassVirtualHP: true,
                    deathCause: deathCause,
                    fallbackReason: "Status effect periodic HP drain"
                );

                return;
            }

            this.ApplyExternalHPDamage
            (
                damageAmount,
                bypassVirtualHP,
                deathCause,
                "Status effect periodic damage"
            );
        }

        // --- Internal APIs ---
        // 1. Explicit HP Self-Cost
        internal void ApplySelfCost(int effectiveCost, CharacterDeathCauseEntry deathCause)
        {
            if (!this.EnsureBound()) return;

            if (this.HPController.IsIncapacitated) return;

            if (this.HPController.IsDeathDisabled) return;

            if (effectiveCost <= 0) return;

            this.HPController.SetRealHPWithoutNotification(this.HPController.CurrentValue - effectiveCost);

            this.HPController.CompleteSelfCost(deathCause);
        }

        // --- Helpers ---
        // 1. Damage Protection
        private bool IsDamageBlocked()
        {
            return this.HPController.IsDead ||
                   this.HPController.IsDeathDisabled ||
                   this.HPController.HasRebirthReceivingProtection;
        }

        // 2. Damage Received Modifiers
        private int ComputeEffectiveDamageReceived(int baseDamage)
        {
            if (baseDamage <= 0) return 0;

            float rawDamage = baseDamage * this.HPController.DamageReceivedMultiplier + this.HPController.DamageReceivedAdditiveFlat;

            return Mathf.Max(0, Mathf.CeilToInt(rawDamage));
        }

        // 3. External Damage Application
        private void ApplyExternalHPDamage(int effectiveDamage, bool bypassVirtualHP, CharacterDeathCauseEntry deathCause, string fallbackReason)
        {
            if (this.IsDamageBlocked()) return;

            if (effectiveDamage <= 0) return;

            // Positive damage during Pre-Rebirth confirms permanent death. Virtual HP does not save it.
            if (this.HPController.IsPreRebirthing)
            {
                CharacterDeathCauseEntry resolvedCause = deathCause ?? CharacterDeathCauseGenerationUtility.Unknown("Pre-Rebirth interrupted: " + fallbackReason);

                this.HPController.Kill(resolvedCause);

                return;
            }

            int previousVirtualHP = this.HPController.CurrentVirtualHP;

            int remainingDamage = effectiveDamage;

            // a. Virtual HP absorption.
            if (!bypassVirtualHP)
            {
                remainingDamage = this.HPController.AbsorbDamageWithVirtualHP(remainingDamage);
            }

            bool virtualHPChanged = previousVirtualHP != this.HPController.CurrentVirtualHP;

            // b. Real HP damage.
            int previousRealHP = this.HPController.CurrentValue;

            bool realHPChanged = false;

            if (remainingDamage > 0)
            {
                realHPChanged = this.HPController.SetRealHPWithoutNotification(previousRealHP - remainingDamage);
            }

            int actualDamage = previousRealHP - this.HPController.CurrentValue;

            // c. Resolve HP depletion.
            CharacterHPDepletionResult result = this.HPController.ResolveHPDepletion(deathCause, fallbackReason, allowRebirth: true);

            // d. Publish resource changes.
            if (virtualHPChanged)
            {
                this.HPController.PublishVirtualHPChanged();
            }

            if (realHPChanged)
            {
                this.HPController.PublishRealHPChanged();

                this.HPController.PublishDamageTaken(actualDamage);
            }

            // e. Resolve visual presentation.
            this.HPController.PlayDamageSequence(result);
        }

        // 4. Status Effect Death Cause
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
    }
}