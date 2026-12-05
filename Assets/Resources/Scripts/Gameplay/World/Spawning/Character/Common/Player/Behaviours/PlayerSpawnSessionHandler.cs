using UnityEngine;

namespace FlameOfTheLost
{
    public class PlayerSpawnSessionHandler : PlayerSpawnerSubBehaviourBase
    {
        // --- Configs ---
        [Header("Configs - Spawn")]
        [SerializeField] private bool _spawnPlayerOnStart = true;
        private bool SpawnPlayerOnStart => _spawnPlayerOnStart;

        // --- Runtime ---
        private bool _hasEnteredGameplay;
        private bool _isSessionInitializing;
        public bool HasEnteredGameplay => _hasEnteredGameplay;
        public bool IsSessionInitializing => _isSessionInitializing;

        // --- Public APIs ---
        //  1. Session State Initialization
        public void InitializeSessionState()
        {
            _hasEnteredGameplay = false;

            _isSessionInitializing = MainMenuSessionRequest.HasPendingRequest || WorldMapTransitionRequest.HasPendingRequest || MapTransitionPointRequest.HasPendingRequest;
        }

        //  2. Pregameplay Initialization
        public void InitializePregameplay()
        {
            if (!this.EnsureBound()) return;

            bool hasPendingSessionRequest = MainMenuSessionRequest.HasPendingRequest || WorldMapTransitionRequest.HasPendingRequest || MapTransitionPointRequest.HasPendingRequest;
            if (hasPendingSessionRequest) return;

            if (this.PlayerSpawner.PlayerSpawnRecord.SpawnPlacementSourceType == CharacterRefreshOrigin.Checkpoint) return;

            PlayerDefaultSpawnPointController firstDefaultSpawnPoint = this.PlayerSpawner.GetFirstDefaultSpawnPoint();
            if (firstDefaultSpawnPoint == null)
            {
                Debug.LogWarning($"[{this.gameObject.name}.{nameof(PlayerSpawnerController)}] No default spawn point found during initialization.", this);
                return;
            }

            this.PlayerSpawner.ActivateSpawnPoint(firstDefaultSpawnPoint);
        }

        //  3. Gameplay Initialization
        public void StartGameplay()
        {
            if (!this.EnsureBound()) return;

            bool hasPendingSessionRequest = MainMenuSessionRequest.HasPendingRequest || WorldMapTransitionRequest.HasPendingRequest || MapTransitionPointRequest.HasPendingRequest;
            if (hasPendingSessionRequest)
            {
                // GameSaveController owns Player placement and session completion for all requested journeys.
                this.PlayerSpawner.PlayerInputHandler?.BlockAllPlayerInputs();
            }
            else if (this.SpawnPlayerOnStart)
            {
                // Direct Play Mode startup without a pending journey or transition request.
                this.PlayerSpawner.SpawnPlayer();
            }

            _hasEnteredGameplay = true;
        }

        //  4. Session Initialization Completion
        public void CompleteSessionInitialization()
        {
            if (!this.EnsureBound()) return;

            _isSessionInitializing = false;

            this.PlayerSpawner.PlayerInputHandler?.UnblockAllPlayerInputs();
        }
    }
}