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
            if (!base.InitializeBehaviour()) return false;

            if (!this.IsBound)
            {
                CharacterRootController characterRootController = this.GetComponentInParent<CharacterRootController>(true);
                if (characterRootController != null)
                {
                    this.Bind(characterRootController);
                }
            }

            return this.EnsureBound();
        }
    }
}