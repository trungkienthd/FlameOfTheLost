namespace FlameOfTheLost
{
    public abstract class GameConditionSubBehaviourBase : FOTLSubBehaviour<GameConditionController>
    {
        // --- References ---
        protected GameConditionController GameConditionController => this.BrainBehaviour;

        // --- Data / Configs ---
        protected GameConditionSystemConfig Config => this.GameConditionController != null
            ? this.GameConditionController.Config
            : null;
    }
}
