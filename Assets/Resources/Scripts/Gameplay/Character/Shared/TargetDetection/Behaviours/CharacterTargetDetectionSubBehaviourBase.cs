namespace FlameOfTheLost
{
    public abstract class CharacterTargetDetectionSubBehaviourBase : FOTLSubBehaviour<CharacterTargetDetectionHandler>
    {
        // --- References ---
        protected CharacterTargetDetectionHandler TargetDetectionHandler => this.BrainBehaviour;

        protected CharacterRootController CharacterRootController => this.IsBound
            ? this.TargetDetectionHandler.GetCharacter()
            : null;

        // --- Configs ---
        protected CharacterTargetDetectionConfig Config => this.IsBound
            ? this.TargetDetectionHandler.Config
            : null;

        // --- Internal APIs ---
        internal bool IsOwnedBy(CharacterTargetDetectionHandler handler)
        {
            return this.IsBound && this.TargetDetectionHandler == handler;
        }
    }
}