using UnityEngine;

namespace FlameOfTheLost
{
    public class AnimalRootController : NeutralCharacterRootController<AnimalProfile>
    {
        // --- Data / Configs ---
        public AnimalProfile AnimalProfile => this.TypedNeutralCharacterProfile;

        // --- References ---
        public AnimalBrainController AnimalBrainController => this.BrainController as AnimalBrainController;
    }
}