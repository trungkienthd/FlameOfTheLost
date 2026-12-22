using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FlameOfTheLost
{
    public class GameSaveController : FOTLMonoBehaviour
    {
        // --- References ---
        [Header("References - Game")]
        [SerializeField] private GameConditionController _gameConditionController;
        [SerializeField] private PlayerSpawnerController _playerSpawnerController;
        [SerializeField] private PlayerRootController _player;
        [SerializeField] private WorldRefreshController _worldRefreshController;
        private GameConditionController GameConditions
        {
            get
            {
                if (GameConditionController.Instance != null) return GameConditionController.Instance;

                return _gameConditionController;
            }
        }
        private PlayerSpawnerController PlayerSpawnerController => _playerSpawnerController;
        private PlayerRootController Player => _player;
        private WorldRefreshController WorldRefreshController => _worldRefreshController;
        private ItemContainerCollectionController ItemContainerCollections => ItemContainerCollectionController.Instance;

        // --- Runtime ---
        private GameSaveFileRepository _repository;
        private GameSaveFileRepository Repository => _repository;

        // --- Events ---
        public event Action GameSaved;
        public event Action GameLoaded;


        // --- Public APIs ---
        //  1. Saving
        public bool SaveGame()
        {
            if (!this.CanSave()) return false;

            // Load previous data to preserve records from other scenes.
            GameSaveData previousSaveData = null;

            if (this.Repository.HasSave())
            {
                if (!this.Repository.TryLoad(out previousSaveData))
                {
                    Debug.LogError($"[{this.gameObject.name}.{nameof(GameSaveController)}] An existing save file could not be loaded. Saving was aborted to prevent data loss.", this);
                    return false;
                }

                if (!this.ValidateSaveData(previousSaveData)) return false;
            }

            GameSaveData saveData = this.CaptureSaveData(previousSaveData);
            if (saveData == null || saveData.GameCondition == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(GameSaveController)}] Cannot save because Game Condition data could not be captured.", this);
                return false;
            }
            if (saveData.ItemContainerCollections?.Records == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(GameSaveController)}] Cannot save because ItemContainer collection data could not be captured.", this);
                return false;
            }

            bool success = this.Repository.Save(saveData);
            if (!success) return false;

            this.GameSaved?.Invoke();

            return true;
        }

        //  2. Loading
        public bool LoadGame()
        {
            if (!this.TryReadSave(out GameSaveData saveData)) return false;

            if (!this.CanRestore()) return false;

            string currentSceneName = SceneManager.GetActiveScene().name;

            // Prevent loading saved data into the wrong scene.
            if (saveData.Version >= 2 && saveData.WorldLocation != null && !string.IsNullOrEmpty(saveData.WorldLocation.SceneName) && saveData.WorldLocation.SceneName != currentSceneName)
            {
                Debug.LogError($"[{nameof(GameSaveController)}] Saved game belongs to scene '{saveData.WorldLocation.SceneName}', not '{currentSceneName}'.", this);
                return false;
            }

            if (!this.RestoreIntoCurrentScene(saveData, null)) return false;

            this.GameLoaded?.Invoke();

            return true;
        }

        //  3. Save File Queries
        public bool HasSaveGame()
        {
            return this.Repository != null && this.Repository.HasSave();
        }
        public static bool TryGetSavedSceneName(out string sceneName)
        {
            sceneName = null;

            GameSaveFileRepository repository = new GameSaveFileRepository();

            if (!repository.TryLoad(out GameSaveData saveData)) return false;

            if (saveData == null) return false;
            if (saveData.Version > GameSaveData.CurrentVersion) return false;

            sceneName = saveData.Version >= 2
                ? saveData.WorldLocation?.SceneName
                : null;

            // Compatibility with older saves.
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                sceneName = "GreenvaleBorderPath";
            }

            return Application.CanStreamedLevelBeLoaded(sceneName);
        }

        //  4. Save File Deletion
        public void DeleteSaveGame()
        {
            this.Repository?.DeleteSave();
        }

        // --- Helpers ---
        //  1. Capture
        private GameSaveData CaptureSaveData(GameSaveData previousSaveData)
        {
            string currentSceneName = SceneManager.GetActiveScene().name;

            GameSaveData saveData = new GameSaveData
            {
                // a. Game Conditions
                GameCondition = this.GameConditions.CaptureSaveData(),

                // b. Item Container Collections
                ItemContainerCollections = this.ItemContainerCollections.CaptureSaveData(),

                // c. Player Spawn
                PlayerSpawn = this.PlayerSpawnerController.CaptureSaveData(),

                // d. Preserve other scenes' spawn records
                ScenePlayerSpawns = previousSaveData?.ScenePlayerSpawns != null
                    ? new List<PlayerSceneSpawnSaveEntry>(previousSaveData.ScenePlayerSpawns)
                    : new List<PlayerSceneSpawnSaveEntry>(),

                // e. Player World Location
                WorldLocation = new PlayerWorldLocationSaveData
                {
                    SceneName = currentSceneName,
                    Position = this.Player.transform.position
                }
            };

            // f. Persistent Player Systems
            saveData.Player.Progression     = this.Player.ProgressionController?.CaptureSaveData();
            saveData.Player.Reward          = this.Player.RewardWalletController?.CaptureSaveData();
            saveData.Player.Inventory       = this.Player.InventoryController?.CaptureSaveData();
            saveData.Player.CombatLoadout   = this.Player.CombatLoadoutController?.CaptureSaveData();
            saveData.Player.CarryLoadout    = this.Player.CarryLoadoutController?.CaptureSaveData();

            // Migrate a previous single-scene spawn record.
            if (previousSaveData != null && previousSaveData.Version < 3 && previousSaveData.PlayerSpawn != null && previousSaveData.WorldLocation != null && !string.IsNullOrEmpty(previousSaveData.WorldLocation.SceneName))
            {
                GameSaveController.SetSceneSpawn(saveData.ScenePlayerSpawns, previousSaveData.WorldLocation.SceneName, previousSaveData.PlayerSpawn);
            }

            // Update the current scene's spawn record.
            GameSaveController.SetSceneSpawn(saveData.ScenePlayerSpawns, currentSceneName, saveData.PlayerSpawn);

            return saveData;
        }

        //  2. Scene Spawn Records
        private static void SetSceneSpawn(List<PlayerSceneSpawnSaveEntry> entries, string sceneName, PlayerSpawnSaveData spawnData)
        {
            if (entries == null) return;

            if (string.IsNullOrWhiteSpace(sceneName)) return;

            if (spawnData == null) return;

            // Remove the previous record for the same scene.
            entries.RemoveAll( entry => entry == null || entry.SceneName == sceneName);

            // Add the latest scene record.
            var spawnSaveEntry = new PlayerSceneSpawnSaveEntry
            {
                SceneName = sceneName,
                Spawn = spawnData
            };
            entries.Add(spawnSaveEntry);
        }
        private PlayerSpawnSaveData FindSceneSpawn(GameSaveData saveData, string sceneName)
        {
            if (saveData.ScenePlayerSpawns != null)
            {
                foreach (PlayerSceneSpawnSaveEntry entry in saveData.ScenePlayerSpawns)
                {
                    if (entry == null) continue;

                    if (entry.SceneName != sceneName) continue;

                    return entry.Spawn;
                }
            }

            // Compatibility with version-1 and version-2 saves.
            if (saveData.Version < 3 && saveData.PlayerSpawn != null)
            {
                bool sameScene = saveData.WorldLocation == null || string.IsNullOrEmpty(saveData.WorldLocation.SceneName) || saveData.WorldLocation.SceneName == sceneName;
                if (sameScene)
                {
                    return saveData.PlayerSpawn;
                }
            }

            return null;
        }

        //  3. Restore
        private bool RestoreIntoCurrentScene(GameSaveData saveData, WorldMapTransitionRequest transitionRequest, MapTransitionPointRequest mapTransitionRequest = null)
        {
            if (!this.CanRestore()) return false;

            string currentSceneName = SceneManager.GetActiveScene().name;

            // a. Suspend Game Condition gameplay observations.
            this.GameConditions.UnbindGameplayReferences();

            // b. Restore ItemContainer collection records.
            this.ItemContainerCollections.RestoreSaveData(saveData.ItemContainerCollections);

            // c. Restore Game Conditions.
            bool isSceneArrival = transitionRequest != null || mapTransitionRequest != null;
            if (isSceneArrival)
            {
                // Restore Persistent conditions while resetting only Global and destination-scene Transient conditions.
                this.GameConditions.RestoreSaveDataForSceneArrival(saveData.GameCondition, currentSceneName);
            }
            else
            {
                // Ordinary Save Reload resets all Transient conditions.
                this.GameConditions.RestoreSaveData(saveData.GameCondition);
            }

            // d. Restore current scene's spawn record.
            PlayerSpawnSaveData spawnData = this.FindSceneSpawn(saveData, currentSceneName);
            if (spawnData == null)
            {
                spawnData = this.PlayerSpawnerController.CreateSceneDefaultSpawnSaveData();
            }

            this.PlayerSpawnerController.RestoreSaveData(spawnData);

            // e. Restore persistent Player systems
            PlayerSaveData playerData = saveData.Player ?? new PlayerSaveData();

            this.Player.ProgressionController.RestoreSaveData(playerData.Progression);
            this.Player.RewardWalletController.RestoreSaveData(playerData.Reward);
            this.Player.InventoryController.RestoreSaveData(playerData.Inventory);  // IMPORTANT: Inventory must be restored before loadouts.
            this.Player.CombatLoadoutController.RestoreSaveData(playerData.CombatLoadout);
            this.Player.CarryLoadoutController.RestoreSaveData(playerData.CarryLoadout);

            PlayerSpawnPlacementContext playerSpawnContext = default;

            // f. Resolve Player placement
            if (mapTransitionRequest != null)
            {
                // f.1. Scene Transition Point
                MapTransitionPointController destinationPoint = GameSaveController.FindArrivalTransitionPoint(mapTransitionRequest.DestinationArrivalKey);

                if (destinationPoint == null)
                {
                    Debug.LogError($"[{nameof(GameSaveController)}] Cannot find destination transition point '{mapTransitionRequest.DestinationArrivalKey}' in scene '{currentSceneName}'.", this);
                    return false;
                }

                // Refresh the Player at the configured arrival position.
                bool placed = this.PlayerSpawnerController.PlacePlayerAtWorldLocation(destinationPoint.ArrivalPosition, CharacterRefreshOrigin.WorldMapTransition, destinationPoint.ArrivalFacing);
                if (!placed) return false;

                // Capture effective NPC progression context. This does NOT activate the associated Player DSP.
                playerSpawnContext = this.CreateArrivalSpawnContext(destinationPoint.AssociatedPlayerSpawnPointProfile, destinationPoint.ArrivalFacing);
                if (!playerSpawnContext.IsValid)
                {
                    Debug.LogError($"[{this.gameObject.name}.{nameof(GameSaveController)}] Invalid Player spawn context for MTP arrival.", this);
                    return false;
                }
            }
            else if(transitionRequest != null)
            {
                // f.2. World Map Transition
                WorldMapBoundaryTransitionHandler boundary = GameSaveController.FindArrivalBoundary(transitionRequest.DestinationBoundary);
                if (boundary == null)
                {
                    Debug.LogError($"[{nameof(GameSaveController)}] Cannot find destination boundary '{transitionRequest.DestinationBoundary}' in scene '{currentSceneName}'.", this);
                    return false;
                }

                // Obtain Player collider dimensions.
                Collider2D playerCollider = this.Player.GetComponent<Collider2D>();

                float halfWidth = playerCollider != null
                    ? playerCollider.bounds.extents.x
                    : 0.5f;
                float halfHeight = playerCollider != null
                    ? playerCollider.bounds.extents.y
                    : 0.5f;

                bool isVerticalBoundary = transitionRequest.DestinationBoundary == WorldMapBoundaryDirection.Left || transitionRequest.DestinationBoundary == WorldMapBoundaryDirection.Right;

                // Safe inward placement distance.
                float inwardOffset = (isVerticalBoundary ? halfWidth : halfHeight) + 0.15f;

                // Clearance from the ends of the boundary.
                float edgeClearance = (isVerticalBoundary ? halfHeight : halfWidth) + 0.05f;

                Bounds bounds = boundary.GetBoundaryBounds();

                float edgeLength = isVerticalBoundary
                    ? bounds.size.y
                    : bounds.size.x;

                edgeClearance = Mathf.Min(edgeClearance, Mathf.Max(0f, edgeLength * 0.49f));

                Vector3 destinationPosition = boundary.CalculateDestinationPosition(transitionRequest.NormalizedBoundaryPosition, inwardOffset, edgeClearance);

                // Refresh the Player once at the destination.
                bool placed = this.PlayerSpawnerController.PlacePlayerAtWorldLocation(destinationPosition, CharacterRefreshOrigin.WorldMapTransition);
                if (!placed) return false;

                // The destination boundary provides the effective progression reference, not the source boundary.
                playerSpawnContext = this.CreateArrivalSpawnContext(boundary.AssociatedPlayerSpawnPointProfile, CharacterFacingStatus.Side);
            }
            else
            {
                // Continue Journey and ordinary Save Reload: restore to the recorded Player DSP or Checkpoint.
                if (!this.PlayerSpawnerController.PlacePlayer())
                {
                    Debug.LogError($"[{this.gameObject.name}.{nameof(GameSaveController)}] Failed to restore Player to the selected Default Spawn Point or Checkpoint.", this);
                    return false;
                }

                if (!PlayerSpawnPlacementContext.TryCreateFromSelectedSpawn(this.PlayerSpawnerController, out playerSpawnContext))
                {
                    Debug.LogError($"[{this.gameObject.name}{nameof(GameSaveController)}] Unable to resolve Player spawn context after save restoration.", this);
                    return false;
                }
            }

            // g. Refresh world content after Player placement.
            if (mapTransitionRequest != null || transitionRequest != null)
            {
                this.WorldRefreshController.RefreshForSceneArrival(playerSpawnContext);
            }
            else
            {
                this.WorldRefreshController.RefreshForSaveReload(playerSpawnContext);
            }

            // h. Rebind GameCondition gameplay dependencies.
            if (!this.GameConditions.BindGameplayReferences())
            {
                Debug.LogError($"[{nameof(GameSaveController)}] Failed to bind GameCondition gameplay references.", this);
                return false;
            }

            return true;
        }
        private PlayerSpawnPlacementContext CreateArrivalSpawnContext(PlayerDefaultSpawnPointProfile associatedProfile, CharacterFacingStatus arrivalFacing)
        {
            if (this.Player == null) return default;

            // Player has already been physically placed.
            CharacterRefreshTarget actualTarget = new CharacterRefreshTarget(this.Player.transform.position, this.Player.transform.rotation, arrivalFacing);

            // Prefer the destination's associated DSP progression.
            if (PlayerSpawnPlacementContext.TryCreateFromArrival(associatedProfile, actualTarget, out PlayerSpawnPlacementContext result)) return result;

            // Compatibility fallback for transition points without an associated DSP Profile.
            Debug.LogWarning($"[{this.gameObject.name}{nameof(GameSaveController)}] Arrival has no associated Player DSP. Falling back to the recorded spawn progression.", this);

            if (PlayerSpawnPlacementContext.TryCreateFromSelectedSpawn(this.PlayerSpawnerController, out result))
            {
                // Preserve the actual arrival position even when progression falls back to the saved spawn point.
                return new PlayerSpawnPlacementContext(result.ProgressionIndex, actualTarget);
            }

            return default;
        }

        //  4. Lookup
        //      4.1. Destination Boundary Lookup
        private static WorldMapBoundaryTransitionHandler FindArrivalBoundary(WorldMapBoundaryDirection direction)
        {
            WorldMapBoundaryTransitionHandler[] handlers = UnityEngine.Object.FindObjectsByType<WorldMapBoundaryTransitionHandler>(FindObjectsSortMode.None);

            foreach (WorldMapBoundaryTransitionHandler handler in handlers)
            {
                if (handler == null) continue;
                if (handler.BoundaryDirection != direction) continue;

                return handler;
            }

            return null;
        }

        //      4.2. Scene Transition Point Lookup
        private static MapTransitionPointController FindArrivalTransitionPoint(string arrivalKey)
        {
            if (string.IsNullOrWhiteSpace(arrivalKey)) return null;

            MapTransitionPointController[] transitionPoints = UnityEngine.Object.FindObjectsByType<MapTransitionPointController>(FindObjectsSortMode.None);

            MapTransitionPointController result = null;

            foreach (MapTransitionPointController transitionPoint in transitionPoints)
            {
                if (transitionPoint == null) continue;
                if (transitionPoint.ArrivalKey != arrivalKey) continue;

                if (result != null)
                {
                    Debug.LogError($"[{nameof(GameSaveController)}] Multiple scene transition points use arrival key '{arrivalKey}'.");
                    return null;
                }

                result = transitionPoint;
            }

            return result;
        }

        //  5. Repository
        private bool TryReadSave(out GameSaveData saveData)
        {
            saveData = null;

            if (this.Repository == null) return false;
            if (!this.Repository.TryLoad(out saveData)) return false;

            return this.ValidateSaveData(saveData);
        }

        //  6. Validation
        private bool CanSave()
        {
            if (this.Repository == null) return false;

            if (this.GameConditions == null || !this.GameConditions.HasValidConfiguration)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(GameSaveController)}] The Game Condition configuration is missing or invalid.", this);
                return false;
            }

            if (!this.ValidateItemContainerCollectionController()) return false;

            if (this.PlayerSpawnerController == null) return false;
            if (this.Player == null) return false;

            if (this.PlayerSpawnerController.IsSessionInitializing)
            {
                Debug.LogWarning($"[{this.gameObject.name}.{nameof(GameSaveController)}] Cannot save while the gameplay session is initializing.", this);
                return false;
            }

            return true;
        }
        private bool ValidateSaveData(GameSaveData saveData)
        {
            if (saveData == null)
            {
                Debug.LogWarning($"[{this.gameObject.name}.{nameof(GameSaveController)}] Loaded save data is null.", this);
                return false;
            }

            if (saveData.Version > GameSaveData.CurrentVersion)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(GameSaveController)}] Save data version {saveData.Version} is newer than the currently supported version {GameSaveData.CurrentVersion}.", this);
                return false;
            }

            // Collection records were introduced in version 4.
            if (saveData.Version >= 4 && saveData.ItemContainerCollections?.Records == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(GameSaveController)}] ItemContainer collection save data is missing or invalid.", this);
                return false;
            }

            return true;
        }
        private bool CanRestore()
        {
            if (this.GameConditions == null || !this.GameConditions.HasValidConfiguration)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(GameSaveController)}] The Game Condition configuration is missing or invalid.", this);
                return false;
            }

            if (!this.ValidateItemContainerCollectionController()) return false;

            if (this.PlayerSpawnerController == null) return false;
            if (this.WorldRefreshController == null) return false;
            if (this.Player == null) return false;

            if (this.Player.ProgressionController   == null) return false;
            if (this.Player.RewardWalletController  == null) return false;
            if (this.Player.InventoryController     == null) return false;
            if (this.Player.CombatLoadoutController == null) return false;
            if (this.Player.CarryLoadoutController  == null) return false;

            return true;
        }
        private bool ValidateItemContainerCollectionController()
        {
            if (this.ItemContainerCollections != null) return true;

            Debug.LogError($"[{this.gameObject.name}.{nameof(GameSaveController)}] {nameof(ItemContainerCollectionController)} is missing.", this);
            return false;
        }

        //  7. Gameplay Session Initialization
        private IEnumerator InitializeGameplaySessionRoutine()
        {
            // a. Determine the requested initialization type.
            bool isWorldMapTransition = WorldMapTransitionRequest.HasPendingRequest;
            bool isSceneTransitionPoint = MapTransitionPointRequest.HasPendingRequest;
            MainMenuJourneyType journeyType = MainMenuSessionRequest.PendingJourneyType;

            // Wait until the scene's initial Start callbacks have completed.
            yield return null;

            if (this.GameConditions == null || !this.GameConditions.HasValidConfiguration)
            {
                this.HandleGameplaySessionInitializationFailure("The Game Condition configuration is missing or invalid.");
                yield break;
            }

            if (!this.ValidateItemContainerCollectionController())
            {
                this.HandleGameplaySessionInitializationFailure($"{nameof(ItemContainerCollectionController)} is missing.");
                yield break;
            }

            if (!isWorldMapTransition && !isSceneTransitionPoint && journeyType == MainMenuJourneyType.None)
            {
                if (this.GameConditions == null)
                {
                    Debug.LogError($"[{this.gameObject.name}.{nameof(GameSaveController)}] GameConditions is missing.", this);
                    yield break;
                }

                // Direct scene entry does not restore Save Data. Preserve Persistent conditions and reset Transient conditions.
                this.GameConditions.UnbindGameplayReferences();

                this.GameConditions.ResetTransientConditionsForScene(SceneManager.GetActiveScene().name);

                if (!this.GameConditions.BindGameplayReferences())
                {
                    Debug.LogError($"[{this.gameObject.name}.{nameof(GameSaveController)}] Failed to initialize GameCondition gameplay references.", this);
                }

                this.WorldRefreshController.RefreshForInitialSceneEntry();

                yield break;
            }

            string currentSceneName = SceneManager.GetActiveScene().name;

            // b. World Map Transition
            if (isWorldMapTransition)
            {
                WorldMapTransitionRequest request = WorldMapTransitionRequest.Pending;

                // b.1. Validate transition request.
                if (request == null)
                {
                    this.HandleGameplaySessionInitializationFailure("Transition request is missing.");
                    yield break;
                }
                if (request.DestinationSceneName != currentSceneName)
                {
                    this.HandleGameplaySessionInitializationFailure($"Transition request targets '{request.DestinationSceneName}', but the current scene is '{currentSceneName}'.");
                    yield break;
                }

                // b.2. Validate destination boundary BEFORE restoring.
                WorldMapBoundaryTransitionHandler destinationBoundary = GameSaveController.FindArrivalBoundary(request.DestinationBoundary);

                if (destinationBoundary == null)
                {
                    this.HandleGameplaySessionInitializationFailure($"Cannot find destination boundary '{request.DestinationBoundary}' in scene '{currentSceneName}'.");
                    yield break;
                }

                // b.3. Read departure save.
                if (!this.TryReadSave(out GameSaveData transitionSaveData))
                {
                    this.HandleGameplaySessionInitializationFailure("Failed to load the saved Player state.");
                    yield break;
                }

                // b.4. Restore Player systems and initialize destination.
                bool transitionSuccess = false;

                try
                {
                    transitionSuccess = this.RestoreIntoCurrentScene(transitionSaveData, request);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }

                if (!transitionSuccess)
                {
                    this.HandleGameplaySessionInitializationFailure("Failed to restore Player state or initialize the destination scene.");
                    yield break;
                }

                // b.5. Complete gameplay initialization.
                this.PlayerSpawnerController.CompleteSessionInitialization();

                // b.6. Clear the transition request.
                WorldMapTransitionRequest.ClearRequest();

                // b.7. Save the Player's new scene and arrival position.
                if (!this.SaveGame())
                {
                    Debug.LogError($"[{nameof(GameSaveController)}] Map transition succeeded, but saving the destination location failed.", this);
                }

                // b.8. Notify listeners.
                this.GameLoaded?.Invoke();

                Debug.Log($"[{nameof(GameSaveController)}] World map transition completed: '{request.SourceSceneName}' → '{currentSceneName}'.", this);

                yield break;
            }

            // c. Scene Transition Point
            if (isSceneTransitionPoint)
            {
                MapTransitionPointRequest request = MapTransitionPointRequest.Pending;
                // c.1. Validate transition request.
                if (request == null)
                {
                    this.HandleGameplaySessionInitializationFailure("Scene transition request is missing.");
                    yield break;
                }

                if (request.DestinationSceneName != currentSceneName)
                {
                    this.HandleGameplaySessionInitializationFailure($"Scene transition request targets '{request.DestinationSceneName}', but the current scene is '{currentSceneName}'.");
                    yield break;
                }

                // c.2. Validate arrival point before restoration.
                MapTransitionPointController arrivalPoint = GameSaveController.FindArrivalTransitionPoint(request.DestinationArrivalKey);
                if (arrivalPoint == null)
                {
                    this.HandleGameplaySessionInitializationFailure($"Cannot find arrival point '{request.DestinationArrivalKey}' in scene '{currentSceneName}'.");
                    yield break;
                }

                // c.3. Read departure save.
                if (!this.TryReadSave(out GameSaveData transitionSaveData))
                {
                    this.HandleGameplaySessionInitializationFailure("Failed to load the saved Player state.");
                    yield break;
                }

                // c.4. Restore Player systems and initialize destination.
                bool transitionSuccess = false;

                try
                {
                    transitionSuccess = this.RestoreIntoCurrentScene(transitionSaveData, null, request);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }

                if (!transitionSuccess)
                {
                    this.HandleGameplaySessionInitializationFailure("Failed to restore Player state or initialize destination scene.");
                    yield break;
                }

                // c.5. Complete gameplay initialization.
                this.PlayerSpawnerController.CompleteSessionInitialization();

                // c.6. Clear the transition request.
                MapTransitionPointRequest.ClearRequest();

                // c.7. Save Player's new scene and arrival position.
                if (!this.SaveGame())
                {
                    Debug.LogError($"[{nameof(GameSaveController)}] Scene transition succeeded, but saving arrival location failed.", this);
                }

                // c.8. Notify listeners.
                this.GameLoaded?.Invoke();

                Debug.Log($"[{nameof(GameSaveController)}] Scene transition completed: '{request.SourceSceneName}' → '{currentSceneName}'.", this);

                yield break;
            }

            // d. Continue Journey
            if (journeyType == MainMenuJourneyType.Continue)
            {
                // c.1. Read saved game.
                if (!this.TryReadSave(out GameSaveData saveData))
                {
                    this.HandleGameplaySessionInitializationFailure("Failed to read the saved Journey.");
                    yield break;
                }

                // c.2. Resolve saved scene.
                string savedSceneName = saveData.Version >= 2
                    ? saveData.WorldLocation?.SceneName
                    : null;
                if (string.IsNullOrWhiteSpace(savedSceneName))
                {
                    savedSceneName = "GreenvaleBorderPath";
                }

                // c.3. Redirect to the saved scene when necessary.
                if (savedSceneName != currentSceneName)
                {
                    if (!Application.CanStreamedLevelBeLoaded(savedSceneName))
                    {
                        this.HandleGameplaySessionInitializationFailure($"Saved scene '{savedSceneName}' cannot be loaded.");
                        yield break;
                    }

                    Debug.Log($"[{nameof(GameSaveController)}] Redirecting Continue Journey to '{savedSceneName}'.", this);

                    // Preserve the Continue request for the destination scene.
                    try
                    {
                        SceneManager.LoadScene(savedSceneName);
                    }
                    catch (Exception exception)
                    {
                        Debug.LogException(exception, this);

                        this.HandleGameplaySessionInitializationFailure($"Failed to load saved scene '{savedSceneName}'.");
                    }

                    yield break;
                }

                // c.4. Restore saved gameplay state.
                bool restoreSuccess = false;

                try
                {
                    restoreSuccess = this.RestoreIntoCurrentScene(saveData, null);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }

                if (!restoreSuccess)
                {
                    this.HandleGameplaySessionInitializationFailure("Failed to restore the saved Journey.");
                    yield break;
                }

                // c.5. Notify listeners.
                this.GameLoaded?.Invoke();

                Debug.Log($"[{nameof(GameSaveController)}] Continue Journey restored successfully in '{currentSceneName}'.", this);
            }

            // d. New Journey
            else if (journeyType == MainMenuJourneyType.New)
            {
                if (this.Repository == null)
                {
                    Debug.LogError($"[{nameof(GameSaveController)}] Cannot initialize New Journey because the repository is missing.", this);
                    MainMenuSessionRequest.ClearRequest();
                    yield break;
                }

                // d.1. Delete previous saved journey.
                this.Repository.DeleteSave();

                // d.2. Reset persistent world progression.
                this.GameConditions.UnbindGameplayReferences();

                this.ItemContainerCollections.ResetCollectionRecords();

                this.GameConditions.ResetConditions();

                // d.3. Reset Player spawn selection.
                if (!this.PlayerSpawnerController.ResetSpawnRecordToSceneDefault())
                {
                    this.HandleGameplaySessionInitializationFailure("Failed to reset Player spawn record for New Journey.");
                    yield break;
                }

                // d.4. Place Player at the selected initial DSP.
                if (!this.PlayerSpawnerController.PlacePlayer())
                {
                    this.HandleGameplaySessionInitializationFailure("Failed to place Player at the initial DSP.");
                    yield break;
                }

                // d.5. Bind current gameplay dependencies.
                if (!this.GameConditions.BindGameplayReferences())
                {
                    this.HandleGameplaySessionInitializationFailure("Failed to initialize GameCondition gameplay references.");
                    yield break;
                }

                // d.6. Refresh the world AFTER Player placement.
                this.WorldRefreshController.RefreshForInitialSceneEntry();

                Debug.Log($"[{nameof(GameSaveController)}] New Journey initialized in '{currentSceneName}'.", this);
            }

            // e. Unsupported Journey Type
            else
            {
                Debug.LogError($"[{nameof(GameSaveController)}] Unsupported journey type: {journeyType}", this);
                MainMenuSessionRequest.ClearRequest();
                yield break;
            }

            // f. Complete session initialization
            this.PlayerSpawnerController.CompleteSessionInitialization();

            // g. Consume Main Menu request
            MainMenuSessionRequest.ClearRequest();
        }

        //  8. World Map Transition Failure
        private void HandleGameplaySessionInitializationFailure(string reason)
        {
            Debug.LogError($"[{nameof(GameSaveController)}] Gameplay session initialization failed: {reason}", this);

            WorldMapTransitionRequest.ClearRequest();
            MapTransitionPointRequest.ClearRequest();
            MainMenuSessionRequest.ClearRequest();

            const string mainMenuSceneName = "MainMenu";

            if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                Debug.LogError($"[{nameof(GameSaveController)}] Cannot return to Main Menu because '{mainMenuSceneName}' is unavailable.", this);
                return;
            }

            try
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        // --- FOTLMonoBehaviour ---
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            _repository = new GameSaveFileRepository();
        }
        protected override void CacheExternalReferences()
        {
            base.CacheExternalReferences();

            if (this.GameConditions == null) _gameConditionController = GameConditionController.Instance ?? UnityEngine.Object.FindFirstObjectByType<GameConditionController>();
            if (this.PlayerSpawnerController == null) _playerSpawnerController = UnityEngine.Object.FindFirstObjectByType<PlayerSpawnerController>();
            if (this.Player == null) _player = UnityEngine.Object.FindFirstObjectByType<PlayerRootController>();
            if (this.WorldRefreshController == null) _worldRefreshController = UnityEngine.Object.FindFirstObjectByType<WorldRefreshController>();
        }
        protected override void ValidateExternalReferences()
        {
            base.ValidateExternalReferences();

            if (this.GameConditions == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(GameSaveController)}] {nameof(this.GameConditions)} is missing.", this);
            }

            if (this.PlayerSpawnerController == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(GameSaveController)}] {nameof(this.PlayerSpawnerController)} is missing.", this);
            }

            if (this.Player == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(GameSaveController)}] {nameof(this.Player)} is missing.", this);
            }

            this.ValidateItemContainerCollectionController();
        }
        protected override void InitializeGameplay()
        {
            base.InitializeGameplay();

            this.StartCoroutine(this.InitializeGameplaySessionRoutine());
        }
    }
}
