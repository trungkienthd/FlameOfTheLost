namespace FlameOfTheLost
{
    public abstract class CharacterAIBehaviourBase : CharacterBehaviourBase<CharacterAIRootController>
    {
        protected CharacterAIRootController CharacterAIRootController => this.TypedRootController;
    }
}