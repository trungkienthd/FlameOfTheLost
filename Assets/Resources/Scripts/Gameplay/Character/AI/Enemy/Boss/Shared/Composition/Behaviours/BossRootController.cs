using UnityEngine;

namespace FlameOfTheLost
{
    public class BossRootController : EnemyRootController
    {
        // --- References ---
        public BossBrainController BossBrainController => this.BrainController as BossBrainController;

        // --- FOTLMonoBehaviour Overrides ---

        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.BossBrainController == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] Brain must inherit from {nameof(BossBrainController)}.", this);
            }
        }
    }
}