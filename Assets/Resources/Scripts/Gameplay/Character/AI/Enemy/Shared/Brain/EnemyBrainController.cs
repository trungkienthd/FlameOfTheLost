namespace FlameOfTheLost
{
    public abstract class EnemyBrainController : CharacterAIBrainController
    {
        // --- References ---
        protected EnemyRootController EnemyRootController => this.CharacterRootController as EnemyRootController;
        protected EnemyInputHandler EnemyInputHandler => this.AIInputHandler as EnemyInputHandler;
    }
}