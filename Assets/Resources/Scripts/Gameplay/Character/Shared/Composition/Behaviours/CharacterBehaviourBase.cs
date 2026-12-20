namespace FlameOfTheLost
{
    public abstract class CharacterBehaviourBase : FOTLSubBehaviour<CharacterRootController>
    {
        // --- References ---
        protected CharacterRootController CharacterRootController => this.BrainBehaviour;

        // --- Public APIs ---
        public string CharacterName => this.CharacterRootController != null
            ? this.CharacterRootController.gameObject.name
            : this.gameObject.name;

        public CharacterRootController GetCharacter()
        {
            return this.CharacterRootController;
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override bool InitializeBehaviour()
        {
            return base.InitializeBehaviour() && this.EnsureBound();
        }
    }
}