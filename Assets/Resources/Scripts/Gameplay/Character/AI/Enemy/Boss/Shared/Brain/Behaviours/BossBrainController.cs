using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class BossBrainController : EnemyBrainController
    {
        // --- References ---
        protected BossRootController BossRootController => this.CharacterRootController as BossRootController;
    }
}
