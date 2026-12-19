namespace FlameOfTheLost
{
    public sealed class StatusEffectLifetimeHandler : StatusEffectSubBehaviourBase
    {
        // --- Internal APIs ---
        internal void Tick(float deltaTime)
        {
            if (!this.EnsureBound()) return;

            for (int i = this.RuntimeStatusEffects.Count - 1; i >= 0; --i)
            {
                RuntimeStatusEffect effect = this.RuntimeStatusEffects[i];

                if (effect != null && effect.Profile != null)
                {
                    effect.TickDuration(deltaTime);
                }

                if (effect == null || effect.IsExpired)
                {
                    this.StatusEffectController.RemoveRuntimeEffectAt(i);
                }
            }
        }
    }
}