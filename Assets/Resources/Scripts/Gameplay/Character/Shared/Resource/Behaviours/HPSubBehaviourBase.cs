namespace FlameOfTheLost
{
    public abstract class HPSubBehaviourBase : FOTLSubBehaviour<HPController>
    {
        protected HPController HPController => this.BrainBehaviour;

        protected CharacterRootController CharacterRootController => this.HPController?.GetCharacter();

        public string CharacterName => this.CharacterRootController != null
            ? this.CharacterRootController.gameObject.name
            : this.gameObject.name;
    }
}