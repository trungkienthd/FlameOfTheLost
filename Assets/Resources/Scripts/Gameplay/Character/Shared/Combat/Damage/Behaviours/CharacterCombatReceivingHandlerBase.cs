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

        protected virtual bool CanReceiveDuringPreRebirth => false;

        // --- Public APIs ---
        //  1. IStatusEffectFlagConsumer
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

            HPController hp = this.HPController;
            if (hp == null) return false;
            if (hp.IsDead || hp.IsDeathDisabled) return false;
            if (hp.HasRebirthReceivingProtection) return false;                     // Fully protected Rebirth and completion refresh.
            if (hp.IsPreRebirthing && !this.CanReceiveDuringPreRebirth) return false;

            return true;
        }
    }
}