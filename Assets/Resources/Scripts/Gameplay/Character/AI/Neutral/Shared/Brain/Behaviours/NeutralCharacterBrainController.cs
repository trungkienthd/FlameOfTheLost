namespace FlameOfTheLost
{
    public class NeutralCharacterBrainController : CharacterAIBrainController
    {
        // --- References ---
        protected NeutralCharacterRootController NeutralCharacterRootController => this.CharacterRootController as NeutralCharacterRootController;
        public NeutralCharacterInputHandler NeutralCharacterInputHandler => this.AIInputHandler as NeutralCharacterInputHandler;
    }
}