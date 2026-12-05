using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public class NPCSpawnPlacementResolver : FOTLMonoBehaviour,
        INPCSpawnPlacementResolver
    {
        // --- References ---
        // 1. Player Spawning
        [Header("References - Player Spawning")]
        [SerializeField] private PlayerSpawnerController _playerSpawner;

        // 2. Progression
        [Header("References - Progression Threshold")]
        [SerializeField] private PlayerDefaultSpawnPointProfile _progressionThresholdProfile;

        // 3. Waiting Spawn Point
        [Header("References - Waiting Player DSP")]
        [SerializeField] private PlayerDefaultSpawnPointController _waitingPlayerDSP;

        // 4. Completed Spawn Point
        [Header("References - Completed NPC DSP")]
        [SerializeField] private NPCDefaultSpawnPointController _completedNPCDSP;

        // --- Data / Configs ---
        // 1. NPC Identity
        [Header("Configs - NPC Identity")]
        [SerializeField] private int _npcId;
        public int NPCId => _npcId;

        // 2. Release Requirements
        [Header("Configs - Release Requirements")]
        [SerializeField] private List<NPCSpawnConditionRequirement> _releaseRequirements = new();

        // 3. Completion Requirements
        [Header("Configs - Completion Requirements")]
        [SerializeField] private List<NPCSpawnConditionRequirement> _completionRequirements = new();

        // 4. Player-relative Placement
        [Header("Configs - Player-relative Placement")]
        [SerializeField] private Vector2 _playerSpawnOffset = new Vector2(1.5f, -0.5f);

        // 5. Waiting Placement
        [Header("Configs - Waiting Placement")]
        [SerializeField] private Vector2 _waitingSpawnOffset = Vector2.zero;

        // --- Public APIs ---
        // 1. INPCSpawnPlacementResolver Implementation
        public bool TryResolveSpawnTarget(NPCSpawnEntry spawnEntry, CharacterRefreshTarget defaultTarget, WorldRefreshContext context, out CharacterRefreshTarget resolvedTarget)
        {
            resolvedTarget = defaultTarget;

            // a. Validate NPC identity.
            if (spawnEntry == null || spawnEntry.NPCProfile == null) return false;
            if (spawnEntry.NPCProfile.Id != this.NPCId) return false;

            GameConditionController conditions = GameConditionController.Instance;
            if (conditions == null)
            {
                Debug.LogWarning($"[{nameof(NPCSpawnPlacementResolver)}] {nameof(GameConditionController)} is missing.", this);
                return false;
            }

            // b. Completion placement has highest priority.
            if (this.HasRequirements(_completionRequirements) && this.AreAllRequirementsSatisfied(_completionRequirements, conditions))
            {
                return this.TryResolveFromSpawnPoint(_completedNPCDSP, Vector2.zero, out resolvedTarget);
            }

            // c. If release requirements are not configured, or not yet satisfied, use the default NPC DSP.
            if (!this.HasRequirements(_releaseRequirements) || !this.AreAllRequirementsSatisfied(_releaseRequirements, conditions)) return true;

            // d. The NPC has been released.
            if (_progressionThresholdProfile == null)
            {
                Debug.LogError($"[{nameof(NPCSpawnPlacementResolver)}] Progression threshold Profile is missing.", this);
                return false;
            }

            // e. Obtain the effective Player spawn context.
            if (!this.TryResolvePlayerSpawnContext(context, out PlayerSpawnPlacementContext playerContext))
            {
                Debug.LogWarning($"[{nameof(NPCSpawnPlacementResolver)}] Player spawn progression could not be resolved.", this);
                return false;
            }

            int threshold = _progressionThresholdProfile.ProgressionIndex;

            // f. Before threshold: NPC waits at a designated Player DSP.
            if (playerContext.ProgressionIndex < threshold)
            {
                return this.TryResolveFromSpawnPoint(_waitingPlayerDSP, _waitingSpawnOffset, out resolvedTarget);
            }

            // g. At or after threshold: NPC appears near the Player's effective spawn.
            CharacterRefreshTarget playerTarget = playerContext.PlayerTarget;

            Vector3 offset = new Vector3(_playerSpawnOffset.x, _playerSpawnOffset.y, 0f);

            resolvedTarget = new CharacterRefreshTarget(playerTarget.Position + offset, playerTarget.Rotation, playerTarget.Facing);

            return true;
        }

        // --- Helpers ---
        // 1. Condition Requirements
        private bool HasRequirements(IReadOnlyList<NPCSpawnConditionRequirement> requirements)
        {
            return requirements != null && requirements.Count > 0;
        }
        private bool AreAllRequirementsSatisfied(IReadOnlyList<NPCSpawnConditionRequirement> requirements, GameConditionController conditions)
        {
            if (!this.HasRequirements(requirements)) return false;

            foreach (NPCSpawnConditionRequirement requirement in requirements)
            {
                if (requirement == null) return false;
                if (!requirement.IsSatisfied(conditions)) return false;
            }

            return true;
        }

        // 2. Placement From a Spawn Point
        private bool TryResolveFromSpawnPoint(CharacterSpawnPointController spawnPoint, Vector2 offset, out CharacterRefreshTarget target)
        {
            target = default;

            if (spawnPoint == null) return false;
            spawnPoint.EnsureSpawnAnchorInitialized();

            Vector3 position = spawnPoint.SpawnPosition + new Vector3(offset.x, offset.y, 0f);

            target = new CharacterRefreshTarget(position, spawnPoint.SpawnRotation, spawnPoint.DefaultFacing);

            return true;
        }

        // 3. Effective Player Spawn Context
        private bool TryResolvePlayerSpawnContext(WorldRefreshContext worldContext, out PlayerSpawnPlacementContext result)
        {
            result = default;

            // Prefer the immutable context supplied by WorldRefreshController.
            if (worldContext.HasPlayerSpawnContext)
            {
                result = worldContext.PlayerSpawnContext;
                return true;
            }

            // Backward-compatible fallback for callers that do not yet supply a Player spawn context.
            if (_playerSpawner == null) return false;

            return PlayerSpawnPlacementContext.TryCreateFromSelectedSpawn(_playerSpawner, out result);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheExternalReferences()
        {
            base.CacheExternalReferences();

            if (_playerSpawner == null) _playerSpawner = UnityEngine.Object.FindFirstObjectByType<PlayerSpawnerController>();
        }

        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.NPCId <= 0)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(NPCSpawnPlacementResolver)}] NPC ID must be positive.", this);
            }

            if (this.HasRequirements(_releaseRequirements))
            {
                if (_progressionThresholdProfile == null)
                {
                    Debug.LogError($"[{this.gameObject.name}.{nameof(NPCSpawnPlacementResolver)}] Progression threshold is missing.", this);
                }

                if (_waitingPlayerDSP == null)
                {
                    Debug.LogError($"[{this.gameObject.name}.{nameof(NPCSpawnPlacementResolver)}] Waiting Player DSP is missing.", this);
                }
            }

            if (this.HasRequirements(_completionRequirements) && _completedNPCDSP == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(NPCSpawnPlacementResolver)}] Completed NPC DSP is missing.", this);
            }
        }
    }
}
