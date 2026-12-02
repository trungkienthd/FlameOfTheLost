using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class CharacterAIRootController : CharacterRootController
    {
        // --- Data / Configs ---
        public abstract CharacterAIProfile CharacterAIProfile { get; }
    }
}
