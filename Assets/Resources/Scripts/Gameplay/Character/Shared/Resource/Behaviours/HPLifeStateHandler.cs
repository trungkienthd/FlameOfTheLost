using UnityEngine;

namespace FlameOfTheLost
{
    [DisallowMultipleComponent]
    public class HPLifeStateHandler : HPSubBehaviourBase
    {
        // --- References ---
        private CharacterRebirthController RebirthController => this.CharacterRootController?.RebirthController;

        // --- Public APIs ---
        //  1. Resolve HP Depletion
        public CharacterHPDepletionResult ResolveHPDepletion(CharacterDeathCauseEntry deathCause, string fallbackReason, bool allowRebirth)
        {
            if (!this.EnsureBound()) return CharacterHPDepletionResult.None;

            if (this.HPController.IsDead) return CharacterHPDepletionResult.DeathConfirmed;

            if (this.HPController.IsRebirthing) return CharacterHPDepletionResult.RebirthStarted;

            if (this.HPController.CurrentValue > 0) return CharacterHPDepletionResult.None;

            // Rebirth eligibility must be checked while still Alive.
            CharacterRebirthController rebirthController = this.RebirthController;

            if (allowRebirth && rebirthController != null && rebirthController.CanBeginRebirth())
            {
                this.BeginRebirth(rebirthController, deathCause, fallbackReason);

                if (this.HPController.IsDead) return CharacterHPDepletionResult.DeathConfirmed;

                if (this.HPController.IsRebirthing) return CharacterHPDepletionResult.RebirthStarted;

                // Rebirth callbacks may have restored the character.
                if (this.HPController.CurrentValue > 0) return CharacterHPDepletionResult.None;
            }

            this.ConfirmTechnicalDeath(deathCause, fallbackReason);

            return this.HPController.IsDead
                ? CharacterHPDepletionResult.DeathConfirmed
                : CharacterHPDepletionResult.None;
        }

        //  2. Explicit Kill
        public void Kill(CharacterDeathCauseEntry deathCause)
        {
            if (!this.EnsureBound()) return;
            if (this.HPController.IsDead) return;

            bool hpChanged = this.HPController.CurrentValue != 0;

            // Explicit Kill bypasses Virtual HP and Rebirth eligibility.
            this.ConfirmTechnicalDeath(deathCause, "Instant Kill");

            if (hpChanged) this.HPController.PublishRealHPChanged();

            if (this.HPController.IsDead)
            {
                this.HPController.PlayDamageSequence(CharacterHPDepletionResult.DeathConfirmed);
            }
        }

        //  3. Complete Rebirth
        internal bool TryCompleteRebirth(int restoredHP)
        {
            if (!this.EnsureBound()) return false;
            if (!this.HPController.IsRebirthing) return false;
            if (this.HPController.IsDeathDisabled) return false;
            if (this.RebirthController == null) return false;

            int resolvedHP = Mathf.Clamp(restoredHP, 1, this.HPController.MaxValue);

            this.HPController.SetLastDeathCause(null);

            // Establish consistent state before publishing callbacks.
            this.HPController.SetLifeStateWithoutNotification(CharacterLifeState.Alive);

            this.HPController.SetRealHPWithoutNotification(resolvedHP);

            this.HPController.PublishRealHPChanged();

            // A callback may have caused another transition.
            if (!this.HPController.IsAlive) return false;

            this.HPController.PublishLifeStateChanged();

            return this.HPController.IsAlive;
        }

        // --- Helpers ---
        //  1. Begin Rebirth
        private void BeginRebirth(CharacterRebirthController rebirthController, CharacterDeathCauseEntry deathCause, string fallbackReason)
        {
            CharacterDeathCauseEntry resolvedCause = deathCause ?? CharacterDeathCauseGenerationUtility.Unknown(fallbackReason);

            this.HPController.SetLifeStateWithoutNotification(CharacterLifeState.Rebirthing);

            this.HPController.SetLastDeathCause(null);

            bool virtualHPChanged = this.HPController.CurrentVirtualHP > 0;

            this.HPController.SetVirtualHPValuesWithoutNotification(0, this.HPController.MaxVirtualHP);

            // RebirthController owns timing, count and suspension.
            rebirthController.BeginRebirth(resolvedCause);

            if (!this.HPController.IsRebirthing) return;

            if (virtualHPChanged)
            {
                this.HPController.PublishVirtualHPChanged();
            }

            if (!this.HPController.IsRebirthing) return;

            this.HPController.PublishLifeStateChanged();
        }

        //  2. Confirm Technical Death
        private void ConfirmTechnicalDeath(CharacterDeathCauseEntry deathCause, string fallbackReason)
        {
            if (this.HPController.IsDead) return;

            bool wasRebirthing = this.HPController.IsRebirthing;

            bool virtualHPChanged = this.HPController.CurrentVirtualHP > 0;

            CharacterDeathCauseEntry resolvedCause = deathCause ?? CharacterDeathCauseGenerationUtility.Unknown(fallbackReason ?? "Unknown death cause");

            this.HPController.SetLastDeathCause(resolvedCause);

            // Establish permanent death before publishing callbacks.
            this.HPController.SetLifeStateWithoutNotification(CharacterLifeState.Dead);

            this.HPController.SetRealHPWithoutNotification(0);

            this.HPController.SetVirtualHPValuesWithoutNotification(0, this.HPController.MaxVirtualHP);

            // Interrupt Rebirth if necessary.
            if (wasRebirthing)
            {
                this.RebirthController?.NotifyRebirthInterrupted(resolvedCause);
            }

            if (!this.HPController.IsDead) return;

            // CharacterDeathHandler receives this notification.
            this.HPController.PublishDeath(resolvedCause);

            if (!this.HPController.IsDead) return;

            if (virtualHPChanged) this.HPController.PublishVirtualHPChanged();

            if (!this.HPController.IsDead) return;

            this.HPController.PublishLifeStateChanged();
        }
    }
}