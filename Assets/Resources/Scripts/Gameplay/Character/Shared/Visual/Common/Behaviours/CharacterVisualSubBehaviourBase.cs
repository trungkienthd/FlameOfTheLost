namespace FlameOfTheLost
{
    public abstract class CharacterVisualSubBehaviourBase : FOTLSubBehaviour<CharacterVisualController>
    {
        // --- References ---
        protected CharacterVisualController VisualController => this.BrainBehaviour;

        protected CharacterRootController CharacterRootController => this.VisualController != null
            ? this.VisualController.GetCharacter()
            : null;

        protected HPController HPController => this.CharacterRootController != null
            ? this.CharacterRootController.ResourcesController.HP
            : null;

        // --- Data / Configs ---
        protected CharacterVisualConfig VisualConfig => this.VisualController != null
            ? this.VisualController.VisualConfig
            : null;

        // --- Runtime ---
        protected bool IsRebirthing => this.HPController != null && this.HPController.IsRebirthing;

        protected bool IsPermanentlyDead => this.HPController != null && this.HPController.IsDead;

        protected bool IsOrdinaryAnimationBlocked => this.IsRebirthing || this.IsPermanentlyDead;
    }
}