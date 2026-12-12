namespace FlameOfTheLost
{
    public class AllyBrainController : CharacterAIBrainController
    {
        // --- References ---
        protected AllyInputHandler AllyInputHandler => this.AIInputHandler as AllyInputHandler;
    }
}