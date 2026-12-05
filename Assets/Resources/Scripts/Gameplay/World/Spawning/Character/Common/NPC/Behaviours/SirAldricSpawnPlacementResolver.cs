
using UnityEngine;

namespace FlameOfTheLost
{
    public class SirAldricSpawnPlacementResolver : FOTLMonoBehaviour, INPCSpawnPlacementResolver
    {
        // --- Constants ---
        private const int SIR_ALDRIC_NPC_ID = 14201;

        // --- Configs ---
        [Header("Configs - Sir Aldric")]
        [SerializeField] private int _npcId = SIR_ALDRIC_NPC_ID;
        public int NPCId => _npcId;

        [Header("Configs - Companion Spawn")]
        [SerializeField] private Vector2 _playerSpawnOffset = new Vector2(1.5f, -0.5f);

        // --- References ---
        [Header("References - Post Boss")]
        [SerializeField] private Transform _postBossSpawnAnchor;

        private GameConditionController GameConditions => GameConditionController.Instance;

        private PlayerRootController Player => UnityEngine.Object.FindFirstObjectByType< PlayerRootController>();

        // --- Public APIs ---
        public bool TryResolveSpawnTarget(NPCSpawnEntry spawnEntry, CharacterRefreshTarget defaultTarget, WorldRefreshContext context, out CharacterRefreshTarget resolvedTarget)
        {
            resolvedTarget = defaultTarget;

            if (spawnEntry == null || spawnEntry.NPCProfile == null) return false;
            if (spawnEntry.NPCProfile.Id != this.NPCId) return false;

            GameConditionController conditions = this.GameConditions;
            if (conditions == null) return false;

            bool accepted       = conditions.GetConditionState(GameConditionKey.QuestAnOathUnbrokenAccepted);
            bool freed          = conditions.GetConditionState(GameConditionKey.QuestAnOathUnbrokenAldricFreed);
            bool completed      = conditions.GetConditionState( GameConditionKey.QuestAnOathUnbrokenCompleted);
            bool bossDefeated   = conditions.GetConditionState( GameConditionKey.ForgottenSanctumGorVakhDefeated);

            // a. Post-boss state takes precedence.
            if (completed || bossDefeated)
            {
                return this.TryResolvePostBossTarget(defaultTarget, out resolvedTarget);
            }

            // b. Imprisoned or awaiting release.
            if (!accepted || !freed)
            {
                resolvedTarget = defaultTarget;
                return true;
            }

            // c. Re-entering the dungeon: Aldric waits at the Forsaken Cells.
            if (context.IsSceneArrival)
            {
                resolvedTarget = defaultTarget;
                return true;
            }

            // d. Initial scene entry.
            if (context.IsInitialSceneEntry)
            {
                resolvedTarget = defaultTarget;
                return true;
            }

            // e. Player respawn or Continue Journey. Aldric rejoins near the restored Player.
            if (context.IsPlayerRespawn || context.IsSaveReload)
            {
                return this.TryResolveCompanionTarget(defaultTarget, out resolvedTarget);
            }

            return true;
        }

        // --- Helpers ---
        //  1. Post-Boss Placement
        private bool TryResolvePostBossTarget(CharacterRefreshTarget defaultTarget, out CharacterRefreshTarget resolvedTarget)
        {
            resolvedTarget = defaultTarget;

            if (_postBossSpawnAnchor == null)
            {
                Debug.LogWarning($"[{nameof(SirAldricSpawnPlacementResolver)}] Post-boss spawn anchor is missing.", this);
                return false;
            }

            resolvedTarget = new CharacterRefreshTarget(_postBossSpawnAnchor.position, _postBossSpawnAnchor.rotation, CharacterFacingStatus.Down);

            return true;
        }

        //  2. Companion Placement
        private bool TryResolveCompanionTarget(CharacterRefreshTarget defaultTarget, out CharacterRefreshTarget resolvedTarget)
        {
            resolvedTarget = defaultTarget;

            PlayerRootController player = this.Player;

            if (player == null)
            {
                Debug.LogWarning(
                    $"[{nameof(SirAldricSpawnPlacementResolver)}] " +
                    "Player could not be found.",
                    this);

                return false;
            }

            Vector3 playerPosition = player.transform.position;

            Vector3 companionPosition = new Vector3(
                playerPosition.x + _playerSpawnOffset.x,
                playerPosition.y + _playerSpawnOffset.y,
                defaultTarget.Position.z);

            resolvedTarget = new CharacterRefreshTarget(
                companionPosition,
                Quaternion.identity,
                defaultTarget.Facing);

            return true;
        }
    }
}
