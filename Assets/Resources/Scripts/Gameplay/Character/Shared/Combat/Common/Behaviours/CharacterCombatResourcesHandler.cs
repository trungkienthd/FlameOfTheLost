namespace FlameOfTheLost
{
    public class CharacterCombatResourcesHandler : CharacterCombatSubBehaviourBase
    {
        public CharacterResourcesController ResourcesController => this.CharacterRootController?.ResourcesController;

        public bool TryPayImmediateCost(ResourceCostEntry resourceCost)
        {
            if (!this.EnsureBound()) return false;

            if (this.CombatController.IsCombatIncapacitated) return false;

            if (this.ResourcesController == null) return false;

            if (!resourceCost.HasAnyCost) return true;

            var response = this.ResourcesController.TryPayCost(resourceCost, out int id);
            if (!response.IsAccepted) return false;

            if (id >= 1)
            {
                this.ResourcesController.ConsumeReservedCost(id);
            }

            return true;
        }

        internal bool TryPayAttackCost(RuntimeCombatAttack attack)
        {
            if (!this.EnsureBound() || this.ResourcesController == null || attack == null) return false;

            var response = this.ResourcesController.TryPayCost(attack.Skill.ResourceCost, out int id);
            if (!response.IsAccepted) return false;

            attack.ReservationID = id;

            return true;
        }

        private bool TryGetTrigger(RuntimeCombatAttack attack, out ResourceCostTriggerType trigger)
        {
            trigger = default;

            if (attack == null || attack.ReservationID < 1 || this.ResourcesController == null) return false;

            if (!this.ResourcesController.TryGetReservationRecord(attack.ReservationID, out var record))
            {
                attack.ReservationID = -1;
                return false;
            }

            trigger = record.ReservedCost.CostTriggerType;

            return true;
        }

        private void Resolve(RuntimeCombatAttack attack, bool refund)
        {
            int id = attack.ReservationID;
            if (id < 1) return;

            // Clear before calling resources: refund may synchronously invoke character callbacks.
            attack.ReservationID = -1;

            if (refund)
            {
                this.ResourcesController?.CancelReservedCost(id, 1f);
            }
            else
            {
                this.ResourcesController?.ConsumeReservedCost(id);
            }
        }

        internal void ResolveOnHitConfirmed(RuntimeCombatAttack attack)
        {
            if (this.TryGetTrigger(attack, out var trigger) && trigger == ResourceCostTriggerType.OnHitConfirmed)
            {
                this.Resolve(attack, false);
            }
        }

        internal void ResolveWindowEnded(RuntimeCombatAttack attack)
        {
            if (!this.TryGetTrigger(attack, out var trigger)) return;

            if (trigger == ResourceCostTriggerType.OnHitConfirmed && attack.UsesIndependentHitboxDelivery)
            {
                // Wait for hit confirmation or the final hitbox to end.
                return;
            }

            this.Resolve(attack, false);
        }

        internal void ResolveInterrupted(RuntimeCombatAttack attack)
        {
            if (!this.TryGetTrigger(attack, out var trigger)) return;

            if (attack.UsesIndependentHitboxDelivery)
            {
                if (attack.HasCommittedDelivery)
                {
                    if (trigger != ResourceCostTriggerType.OnHitConfirmed)
                    {
                        this.Resolve(attack, false);
                    }

                    return;
                }

                // Interrupted before independent hitbox delivery.
                this.Resolve(attack, true);

                return;
            }

            // Preserve existing Melee behaviour.
            // Self follows the same cost policy.
            this.Resolve(attack, refund: !attack.WindowStarted);
        }

        internal void ResolveFinalOutcome(RuntimeCombatAttack attack)
        {
            if (!this.TryGetTrigger(attack, out var trigger)) return;

            bool refund = trigger == ResourceCostTriggerType.OnHitConfirmed && attack.UsesIndependentHitboxDelivery && !attack.HasConfirmedHit;

            this.Resolve(attack, refund);
        }

        // Authoritative resource reservation store is cleared by CharacterResourcesController on death/refresh; attack generation invalidation prevents stale callbacks.
        public void ClearCombatReservationsAfterCharacterRefreshment() 
        {
        }
    }
}
