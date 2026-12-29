using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public class BossDefaultSpawnPointController : EnemyDefaultSpawnPointController
    {
        // --- Data / Configs ---
        public BossDefaultSpawnPointProfile BossProfile => this.Profile as BossDefaultSpawnPointProfile;

        public IReadOnlyList<BossSpawnEntry> BossSpawnEntries => this.BossProfile != null
            ? this.BossProfile.EnemySpawnEntries
            : null;

        public override IReadOnlyList<EnemySpawnEntry> EnemySpawnEntries => this.BossSpawnEntries;

        // --- FOTLMonoBehaviour Overrides ---
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.Profile != null && this.BossProfile == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(BossDefaultSpawnPointController)}] Requires a {nameof(BossDefaultSpawnPointProfile)}.", this);
                return;
            }

            if (this.BossSpawnEntries == null) return;

            foreach (BossSpawnEntry entry in this.BossSpawnEntries)
            {
                if (entry != null && entry.IsValid) continue;

                Debug.LogError($"[{this.gameObject.name}.{nameof(BossDefaultSpawnPointController)}] Invalid boss spawn entry.", this);
            }
        }
    }
}