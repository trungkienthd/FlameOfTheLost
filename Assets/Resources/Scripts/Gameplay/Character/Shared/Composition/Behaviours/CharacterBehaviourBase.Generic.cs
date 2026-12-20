using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class CharacterBehaviourBase<TRoot> : CharacterBehaviourBase
        where TRoot : CharacterRootController
    {
        // --- References ---
        protected TRoot TypedRootController => this.CharacterRootController as TRoot;

        // --- FOTLMonoBehaviour Overrides ---
        protected override bool InitializeBehaviour()
        {
            if (!base.InitializeBehaviour()) return false;

            if (this.TypedRootController == null)
            {
                Debug.LogError($"[{this.CharacterName}.{this.GetType().Name}] Expected {typeof(TRoot).Name}, but bound to {this.CharacterRootController.GetType().Name}.", this);
                return false;
            }

            return true;
        }
    }
}