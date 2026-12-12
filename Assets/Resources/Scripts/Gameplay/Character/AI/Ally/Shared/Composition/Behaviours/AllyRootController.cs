using UnityEngine;

namespace FlameOfTheLost
{
    public class AllyRootController : CharacterAIRootController<AllyProfile>
    {
        // --- Data / Configs ---
        public AllyProfile AllyProfile => this.TypedProfile;

        // --- References ---
        public AllyInputHandler EnemyInputHandler => this.AIInputHandler as AllyInputHandler;
        public AllyBrainController EnemyBrainController => this.BrainController as AllyBrainController;
    }
}