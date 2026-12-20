namespace FlameOfTheLost
{
    public abstract class NeutralCharacterBehaviourBase : CharacterBehaviourBase<NeutralCharacterRootController>
    {
        protected NeutralCharacterRootController NeutralCharacterRootController => this.TypedRootController;

        public NeutralCharacterRootController GetNeutralCharacter() => this.NeutralCharacterRootController;
    }
}