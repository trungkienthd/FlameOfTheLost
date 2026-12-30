namespace FlameOfTheLost
{
    public abstract class GorVakhBrainSubBehaviourBase : FOTLSubBehaviour<GorVakhBrainController>
    {
        protected GorVakhBrainController GorVakhBrain => this.BrainBehaviour;

        protected BossRootController BossRootController => this.GorVakhBrain?.GetCharacter() as BossRootController;

        protected GorVakhBrainConfig Config => this.GorVakhBrain?.Config;

        protected EnemyInputHandler EnemyInputHandler => this.BossRootController?.AIInputHandler as EnemyInputHandler;

        protected CharacterCombatController CombatController => this.BossRootController?.CombatController;

        protected CharacterCombatLoadoutController CombatLoadoutController => this.BossRootController?.CombatLoadoutController;

        protected CharacterDodgeController DodgeController => this.BossRootController?.DodgeController;

        protected CharacterResourcesController ResourcesController => this.BossRootController?.ResourcesController;

        protected InventoryController InventoryController => this.BossRootController?.InventoryController;

        protected CharacterTargetDetectionHandler TargetDetectionHandler => this.BossRootController?.TargetDetectionHandler;
    }
}