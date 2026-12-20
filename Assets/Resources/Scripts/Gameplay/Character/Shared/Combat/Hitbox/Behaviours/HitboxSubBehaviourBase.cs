namespace FlameOfTheLost
{
    public abstract class HitboxSubBehaviourBase : FOTLSubBehaviour<HitboxController>
    {
        protected HitboxController HitboxController => this.BrainBehaviour;
    }
}
