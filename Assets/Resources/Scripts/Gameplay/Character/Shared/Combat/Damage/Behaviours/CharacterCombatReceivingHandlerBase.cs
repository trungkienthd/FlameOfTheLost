namespace FlameOfTheLost
{
    public abstract class CharacterCombatReceivingHandlerBase : CharacterCombatSubBehaviourBase,
        IStatusEffectFlagConsumer
    {
        // --- References ---
        protected CharacterResourcesController ResourcesController => this.CharacterRootController?.ResourcesController;

        protected HPController HPController => this.ResourcesController?.HP;

        // --- Receiving Rules ---
        protected abstract StatusEffectFlagTarget IgnoreReceivingFlagTarget
        {
            get;
        }

        protected abstract bool IgnoreReceiving
        {
            get;
            set;
        }

        protected virtual bool CanReceiveDuringRebirth => false;

        // --- Public APIs ---
        //  1. IStatusEffectFlagConsumer implementation
        public void SetStatusEffectFlag(StatusEffectFlagTarget flagType, bool value)
        {
            if (flagType == this.IgnoreReceivingFlagTarget)
            {
                this.IgnoreReceiving = value;
            }
        }

        // --- Helpers ---
        protected bool CanReceive()
        {
            if (!this.EnsureBound()) return false;
            if (this.IgnoreReceiving) return false;
            if (this.CombatController.IsDeathDisabled) return false;

            HPController hpController = this.HPController;

            if (hpController == null) return false;
            if (hpController.IsDead) return false;
            if (hpController.IsDeathDisabled) return false;

            if (hpController.IsRebirthing && !this.CanReceiveDuringRebirth) return false;

            return true;
        }
    }
}