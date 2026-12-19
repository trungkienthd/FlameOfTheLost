namespace FlameOfTheLost
{
    public abstract class StatusEffectContributionHandlerBase : StatusEffectSubBehaviourBase
    {
        internal void InitializeConsumers()
        {
            if (!this.EnsureBound()) return;

            this.RegisterConsumers();
        }

        protected abstract void RegisterConsumers();

        public abstract void Recompute();

        public abstract void ClearAndApply();

        protected static bool IsActive(RuntimeStatusEffect effect) => effect != null && effect.IsActive;
    }
}