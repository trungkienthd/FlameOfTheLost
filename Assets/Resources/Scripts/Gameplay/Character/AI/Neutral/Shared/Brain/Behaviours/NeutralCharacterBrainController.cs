namespace FlameOfTheLost
{
    public class NeutralCharacterBrainController : CharacterAIBrainController
    {
        // --- References ---
        protected NeutralCharacterRootController NeutralCharacterRootController => this.CharacterRootController as NeutralCharacterRootController;
        protected NeutralCharacterInputHandler NeutralCharacterInputHandler => this.AIInputHandler as NeutralCharacterInputHandler;
    }
}