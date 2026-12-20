namespace FlameOfTheLost
{
    public abstract class EnemyBehaviourBase : CharacterBehaviourBase<EnemyRootController>
    {
        protected EnemyRootController EnemyRootController => this.TypedRootController;

        public EnemyRootController GetEnemy() => this.EnemyRootController;
    }
}