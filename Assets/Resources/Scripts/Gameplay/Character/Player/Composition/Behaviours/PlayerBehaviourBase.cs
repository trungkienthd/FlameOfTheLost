namespace FlameOfTheLost
{
    public abstract class PlayerBehaviourBase : CharacterBehaviourBase<PlayerRootController>
    {
        protected PlayerRootController PlayerRootController => this.TypedRootController;

        public PlayerRootController GetPlayer() => this.PlayerRootController;
    }
}