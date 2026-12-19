namespace FlameOfTheLost
{
    public abstract class CharacterResourcesSubBehaviourBase : FOTLSubBehaviour<CharacterResourcesController>
    {
        protected CharacterResourcesController ResourcesController => this.BrainBehaviour;

        protected CharacterRootController CharacterRootController => this.ResourcesController?.GetCharacter();

        public string CharacterName => this.CharacterRootController != null
            ? this.CharacterRootController.gameObject.name
            : this.gameObject.name;

        public CharacterRootController GetCharacter()
        {
            return this.CharacterRootController;
        }
    }
}