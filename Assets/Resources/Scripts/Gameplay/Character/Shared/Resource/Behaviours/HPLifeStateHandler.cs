using UnityEngine;

namespace FlameOfTheLost
{
    [DisallowMultipleComponent]
    public class HPLifeStateHandler : HPSubBehaviourBase
    {
        // --- References ---
        private CharacterRebirthController RebirthController => this.CharacterRootController?.RebirthController;

        // --- Public APIs ---
        // 1. Resolve HP Depletion
        public CharacterHPDepletionResult ResolveHPDepletion(CharacterDeathCauseEntry deathCause, string fallbackReason, bool allowRebirth)
        {
            if (!this.EnsureBound()) return CharacterHPDepletionResult.None;

            if (this.HPController.IsDead) return CharacterHPDepletionResult.DeathConfirmed;
            if (this.HPController.HasRebirthReceivingProtection) return CharacterHPDepletionResult.None;

            if (this.HPController.IsPreRebirthing)
            {
                return CharacterHPDepletionResult.PreRebirthStarted;
            }

            if (this.HPController.CurrentValue > 0) return CharacterHPDepletionResult.None;

            CharacterRebirthController rebirthController = this.RebirthController;

            // Eligibility is evaluated before leaving Alive.
            if (allowRebirth && rebirthController != null && rebirthController.CanBeginRebirth())
            {
                this.BeginPreRebirth(rebirthController, deathCause, fallbackReason);

                if (this.HPController.IsDead)
                {
                    return CharacterHPDepletionResult.DeathConfirmed;
                }

                if (this.HPController.IsInRebirthProcess)
                {
                    return CharacterHPDepletionResult.PreRebirthStarted;
                }

                // A callback may have refreshed the character.
                if (this.HPController.CurrentValue > 0)
                {
                    return CharacterHPDepletionResult.None;
                }
            }

            this.ConfirmTechnicalDeath(deathCause, fallbackReason);

            return this.HPController.IsDead
                ? CharacterHPDepletionResult.DeathConfirmed
                : CharacterHPDepletionResult.None;
        }

        // 2. Explicit Kill
        public void Kill(CharacterDeathCauseEntry deathCause)
        {
            if (!this.EnsureBound()) return;

            if (this.HPController.IsDead) return;

            // Prevent forced death from interrupting a partially completed, synchronous refresh transaction.
            if (this.HPController.IsRebirthRefreshInProgress) return;

            bool hpChanged = this.HPController.CurrentValue != 0;

            this.ConfirmTechnicalDeath(deathCause, "Instant Kill");

            if (!this.HPController.IsDead) return;

            if (hpChanged)
            {
                this.HPController.PublishRealHPChanged();
            }

            if (this.HPController.IsDead)
            {
                this.HPController.PlayDamageSequence(CharacterHPDepletionResult.DeathConfirmed);
            }
        }

        // 3. Enter Protected Rebirth
        internal bool TryEnterRebirth()
        {
            if (!this.EnsureBound()) return false;

            if (!this.HPController.IsPreRebirthing) return false;

            if (this.HPController.IsDeathDisabled) return false;

            this.HPController.SetLifeStateWithoutNotification(CharacterLifeState.Rebirthing);

            this.HPController.PublishLifeStateChanged();

            return this.HPController.IsRebirthing;
        }

        // --- Helpers ---
        //  1. Begin Pre-Rebirth
        private void BeginPreRebirth(CharacterRebirthController rebirthController, CharacterDeathCauseEntry deathCause, string fallbackReason)
        {
            CharacterDeathCauseEntry resolvedCause = deathCause ?? CharacterDeathCauseGenerationUtility.Unknown(fallbackReason);

            this.HPController.SetLifeStateWithoutNotification(CharacterLifeState.PreRebirthing);

            this.HPController.SetLastDeathCause(null);

            bool virtualHPChanged = this.HPController.CurrentVirtualHP > 0;

            this.HPController.SetVirtualHPValuesWithoutNotification(0, this.HPController.MaxVirtualHP);

            rebirthController.BeginPreRebirth(resolvedCause);

            if (!this.HPController.IsPreRebirthing) return;

            if (virtualHPChanged)
            {
                this.HPController.PublishVirtualHPChanged();
            }

            if (!this.HPController.IsPreRebirthing) return;

            this.HPController.PublishLifeStateChanged();
        }

        // 2. Confirm Technical Death
        private void ConfirmTechnicalDeath(CharacterDeathCauseEntry deathCause, string fallbackReason)
        {
            if (this.HPController.IsDead) return;

            bool wasInRebirthProcess = this.HPController.IsInRebirthProcess;

            bool virtualHPChanged = this.HPController.CurrentVirtualHP > 0;

            CharacterDeathCauseEntry resolvedCause = deathCause ?? CharacterDeathCauseGenerationUtility.Unknown(fallbackReason ?? "Unknown death cause");

            this.HPController.SetLastDeathCause(resolvedCause);

            this.HPController.SetLifeStateWithoutNotification(CharacterLifeState.Dead);

            this.HPController.SetRealHPWithoutNotification(0);

            this.HPController.SetVirtualHPValuesWithoutNotification(0, this.HPController.MaxVirtualHP);

            if (wasInRebirthProcess)
            {
                this.RebirthController?.NotifyRebirthInterrupted(resolvedCause);
            }

            if (!this.HPController.IsDead) return;

            this.HPController.PublishDeath(resolvedCause);

            if (!this.HPController.IsDead) return;

            if (virtualHPChanged)
            {
                this.HPController.PublishVirtualHPChanged();
            }

            if (!this.HPController.IsDead) return;

            this.HPController.PublishLifeStateChanged();
        }
    }
}