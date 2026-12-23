namespace FlameOfTheLost
{
    public abstract class CharacterVisualSubBehaviourBase : FOTLSubBehaviour<CharacterVisualController>
    {
        // --- References ---
        protected CharacterVisualController VisualController => this.BrainBehaviour;

        protected CharacterRootController CharacterRootController => this.VisualController?.GetCharacter();

        protected HPController HPController => this.CharacterRootController?.ResourcesController?.HP;

        // --- Data / Configs ---
        protected CharacterVisualConfig VisualConfig => this.VisualController?.VisualConfig;

        // --- Runtime ---
        protected bool IsPreRebirthing => this.VisualController?.IsPreRebirthing == true;

        protected bool IsRebirthing => this.VisualController?.IsRebirthing == true;

        protected bool IsInRebirthProcess => this.VisualController?.IsInRebirthProcess == true;

        protected bool IsPermanentlyDead => this.VisualController?.IsPermanentlyDead == true;

        protected bool IsOrdinaryAnimationBlocked => this.VisualController?.IsOrdinaryAnimationBlocked == true;
    }
}