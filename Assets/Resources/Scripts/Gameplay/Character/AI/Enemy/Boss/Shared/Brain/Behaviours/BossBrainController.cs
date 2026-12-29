using UnityEngine;

namespace FlameOfTheLost
{
    public class BossBrainController : EnemyBrainController
    {
        // --- References ---
        protected BossRootController BossRootController => this.CharacterRootController as BossRootController;
    }
}
