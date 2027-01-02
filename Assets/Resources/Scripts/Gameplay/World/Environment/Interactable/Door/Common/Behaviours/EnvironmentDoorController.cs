using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace FlameOfTheLost
{
    [RequireComponent(typeof(EnvironmentDoorCeilingVisibilityController))]
    public class EnvironmentDoorController : FOTLWorldObjectProfileBehaviour<EnvironmentDoorProfile>,
        IPlayerInteractable,
        IPlayerInteractionPromptSource,
        IPlayerInteractionPromptRefreshNotifier
    {
        // --- Data / Configs ---
        public IReadOnlyList<EnvironmentDoorTileEntry> TileEntries => this.Profile != null
            ? this.Profile.TileEntries
            : Array.Empty<EnvironmentDoorTileEntry>();

        public EnvironmentDoorType DoorType => this.Profile != null
            ? this.Profile.DoorType
            : EnvironmentDoorType.SwitchControlled;

        public bool IsAlwaysOpen => this.Profile != null && this.Profile.IsAlwaysOpen;
        public bool CanChangeState => this.Profile != null && this.Profile.CanChangeState;

        public bool RequiresBlockingColliders => this.Profile != null && this.Profile.RequiresBlockingColliders;

        // --- References ---
        //  1. Tilemaps
        [Header("Tilemaps")]
        [SerializeField] private Tilemap _backgroundTilemap;
        [SerializeField] private Tilemap _foregroundTilemap;
        private Tilemap BackgroundTilemap => _backgroundTilemap;
        private Tilemap ForegroundTilemap => _foregroundTilemap;

        //  2. Blocking Colliders
        [Header("Blocking Colliders")]
        [SerializeField] private List<Collider2D> _blockingColliders = new();
        public IReadOnlyList<Collider2D> BlockingColliders => _blockingColliders;

        //  3. Gate Area
        [Header("Gate Area")]
        [SerializeField] private BoxCollider2D _gateAreaCollider;
        private BoxCollider2D GateAreaCollider => _gateAreaCollider;

        public EnvironmentDoorGateDirection GateDirection => this.Profile != null
            ? this.Profile.GateDirection
            : EnvironmentDoorGateDirection.LeftToRight;

        //  4. Sub-Behaviours
        [Header("Sub-Behaviours")]
        [SerializeField] private EnvironmentDoorCeilingVisibilityController _ceilingVisibilityController;
        private EnvironmentDoorCeilingVisibilityController CeilingVisibilityController => _ceilingVisibilityController;

        //  5. Game Conditions
        private GameConditionController GameConditions => GameConditionController.Instance;

        private GameConditionController _boundConditionController;

        // --- Runtime ---
        private bool _isReady;
        public bool IsReady => _isReady;

        private bool _isLocked = true;
        public bool IsLocked => _isLocked;
        public bool IsUnlocked => !_isLocked;

        // Represents the requested state independently of the lock.
        private bool _requestedOpen;

        private bool _isOpen;
        public bool IsOpen => _isOpen;
        public bool IsClosed => !_isOpen;

        // --- Events ---
        public event Action<bool> OnDoorStateChanged;
        public event Action<bool> OnDoorLockStateChanged;

        public event Action PromptRefreshRequested;

        // --- Public APIs ---
        // 1. Door State
        public void Open()
        {
            this.TrySetOpen(true);
        }
        public void Close()
        {
            this.TrySetOpen(false);
        }

        public void Toggle()
        {
            this.TryToggle();
        }

        public void SetOpen(bool isOpen)
        {
            this.TrySetOpen(isOpen);
        }

        public bool TrySetOpen(bool isOpen)
        {
            if (!this.IsReady) return false;
            if (this.Profile == null) return false;
            if (!this.CanChangeState) return false;

            // Re-evaluate before accepting a state change.
            this.RefreshDoorState();

            if (this.IsLocked) return false;

            _requestedOpen = isOpen;

            this.RefreshDoorState();

            return true;
        }

        public bool TryToggle()
        {
            if (!this.IsReady) return false;
            if (!this.CanChangeState) return false;

            this.RefreshDoorState();

            if (this.IsLocked) return false;

            return this.TrySetOpen(!this.IsOpen);
        }

        //  2. Gate Position
        public bool TryGetGatePositionState(GameObject character, out EnvironmentDoorGatePositionState state)
        {
            state = default;

            if (character == null) return false;

            if (this.GateAreaCollider == null) return false;
            if (!this.GateAreaCollider.enabled) return false;
            if (!this.GateAreaCollider.gameObject.activeInHierarchy) return false;
            if (!this.GateAreaCollider.isTrigger) return false;

            Collider2D characterCollider = this.GetCharacterBodyCollider(character);
            if (characterCollider == null) return false;

            // Check overlap before determining the side.
            ColliderDistance2D distance = this.GateAreaCollider.Distance(characterCollider);
            if (!distance.isValid) return false;
            if (distance.isOverlapped || distance.distance <= 0f)
            {
                state = EnvironmentDoorGatePositionState.Inside;
                return true;
            }

            // Determine which local axis separates the two sides.
            Vector2 gateDirection = this.GetGateDirection();
            if (gateDirection == Vector2.zero) return false;

            Vector2 gateCenter = this.GateAreaCollider.bounds.center;
            Vector2 characterCenter = characterCollider.bounds.center;

            Vector2 displacement = characterCenter - gateCenter;

            float signedDistance = Vector2.Dot(displacement, gateDirection);

            state = signedDistance < 0f
                ? EnvironmentDoorGatePositionState.Outside
                : EnvironmentDoorGatePositionState.OppositeSide;

            return true;
        }

        //  3. Ceiling Visibility
        public void SetCeilingVisibilityPlayer(GameObject player)
        {
            this.CeilingVisibilityController?.SetPlayer(player);
        }

        public void RefreshCeilingVisibility()
        {
            this.CeilingVisibilityController?.RefreshCeilingVisibility();
        }

        //  4. Direct Door Interaction
        public int InteractionPromptPriority => this.Profile != null
            ? this.Profile.InteractionPromptPriority
            : 0;
        public bool CanInteract(GameObject interactor)
        {
            if (!this.isActiveAndEnabled) return false;
            if (!this.IsReady) return false;
            if (this.Profile == null) return false;
            if (interactor == null) return false;

            // SwitchControlled doors receive interactions through their corresponding Door Switches.
            if (!this.IsAlwaysOpen) return false;

            return this.IsLocked;
        }
        public bool TryInteract(GameObject interactor)
        {
            if (!this.CanInteract(interactor)) return false;

            this.ShowLockedMessage();

            // Inspection provides feedback but does not open the door.
            return false;
        }

        public bool CanShowInteractionPrompt(GameObject interactor)
        {
            return this.CanInteract(interactor);
        }
        public string GetInteractionPromptText(GameObject interactor)
        {
            if (!this.CanShowInteractionPrompt(interactor)) return string.Empty;

            return this.Profile.LockedPromptText;
        }

        public void ShowLockedMessage()
        {
            if (this.Profile == null) return;

            PlayerWorldMessagePanelController panel = PlayerWorldMessagePanelController.Instance;

            if (panel == null)
            {
                Debug.LogWarning($"[{this.name}.{nameof(EnvironmentDoorController)}] World Message Panel is unavailable.", this);
                return;
            }

            panel.Show(this.Profile.LockedMessageText);
        }

        // --- Helpers ---
        //  1. Door State
        private void RefreshDoorState(bool forceRefresh = false)
        {
            if (!this.IsReady) return;
            if (this.Profile == null) return;

            bool previousLocked = this.IsLocked;
            bool previousOpen = this.IsOpen;

            // a. Evaluate the authoritative Game Conditions.
            _isLocked = !this.AreOpeningConditionsSatisfied();

            // b. Resolve the effective open state.
            _isOpen = !this.IsLocked && (this.IsAlwaysOpen || _requestedOpen);

            bool lockStateChanged = previousLocked != this.IsLocked;
            bool openStateChanged = previousOpen != this.IsOpen;

            // c. Synchronize the world representation.
            if (forceRefresh || openStateChanged)
            {
                this.RefreshDoorTiles();
                this.RefreshDoorCollision();
            }

            // d. Publish state changes.
            if (openStateChanged)
            {
                this.OnDoorStateChanged?.Invoke(this.IsOpen);
            }

            if (lockStateChanged)
            {
                this.OnDoorLockStateChanged?.Invoke(this.IsLocked);
                this.PromptRefreshRequested?.Invoke();
            }
        }

        //  2. Door Tiles
        private void RefreshDoorTiles()
        {
            if (this.BackgroundTilemap == null) return;
            if (this.ForegroundTilemap == null) return;

            // AlwaysOpen doors retain their open visual appearance.
            bool useOpenTiles = this.IsAlwaysOpen || this.IsOpen;

            // a. Clear managed cells.
            foreach (EnvironmentDoorTileEntry entry in this.TileEntries)
            {
                if (entry == null) continue;

                Vector3Int cellPosition = entry.CellPosition;

                this.BackgroundTilemap.SetTile(cellPosition, null);
                this.ForegroundTilemap.SetTile(cellPosition, null);
            }

            // b. Repaint managed cells.
            foreach (EnvironmentDoorTileEntry entry in this.TileEntries)
            {
                if (entry == null) continue;

                TileBase targetTile = entry.GetTile(useOpenTiles);
                if (targetTile == null) continue;

                EnvironmentDoorTileSorting sorting = entry.GetSorting(useOpenTiles);

                Tilemap targetTilemap = this.GetTargetTilemap(sorting);

                if (targetTilemap == null) continue;

                targetTilemap.SetTile(entry.CellPosition, targetTile);
            }
        }

        private Tilemap GetTargetTilemap(EnvironmentDoorTileSorting sorting)
        {
            switch (sorting)
            {
                case EnvironmentDoorTileSorting.Background:
                    return this.BackgroundTilemap;

                case EnvironmentDoorTileSorting.Foreground:
                    return this.ForegroundTilemap;

                default:
                    return this.BackgroundTilemap;
            }
        }

        //  3. Door Collision
        private void RefreshDoorCollision()
        {
            foreach (Collider2D blockingCollider in this.BlockingColliders)
            {
                if (!this.IsValidBlockingCollider(blockingCollider)) continue;

                blockingCollider.isTrigger = false;
                blockingCollider.enabled = this.IsClosed;
            }
        }

        //  4. Gate Position
        private Vector2 GetGateDirection()
        {
            if (this.GateAreaCollider == null) return Vector2.zero;

            Transform gateTransform = this.GateAreaCollider.transform;

            Vector2 direction = this.GateDirection switch
            {
                EnvironmentDoorGateDirection.LeftToRight =>     gateTransform.right,
                EnvironmentDoorGateDirection.RightToLeft =>    -gateTransform.right,
                EnvironmentDoorGateDirection.BottomToTop =>     gateTransform.up,
                EnvironmentDoorGateDirection.TopToBottom =>    -gateTransform.up,

                _ => Vector2.zero
            };

            return direction.normalized;
        }

        private Collider2D GetCharacterBodyCollider(GameObject character)
        {
            Collider2D[] colliders = character.GetComponentsInChildren<Collider2D>();

            foreach (Collider2D collider in colliders)
            {
                if (collider == null) continue;
                if (!collider.enabled) continue;
                if (!collider.gameObject.activeInHierarchy) continue;
                if (collider.isTrigger) continue;

                return collider;
            }

            return null;
        }

        //  5. Opening Conditions
        private bool AreOpeningConditionsSatisfied()
        {
            if (this.Profile == null) return false;

            if (!this.Profile.HasOpeningConditions) return true;

            if (this.GameConditions == null) return false;
            if (!this.GameConditions.HasValidConfiguration) return false;

            // Prevent invalid or unregistered keys from unlocking the door.
            foreach (GameConditionRequirementEntry requirement in this.Profile.OpeningConditions)
            {
                if (requirement == null) return false;
                if (requirement.ConditionKey == GameConditionKey.None) return false;

                if (!this.GameConditions.ConditionStates.ContainsKey(requirement.ConditionKey)) return false;
            }

            return GameConditionEvaluator.AreConditionsSatisfied
            (
                requirements:           this.Profile.OpeningConditions,
                combinationType:        GameConditionCombinationType.All,
                conditionController:    this.GameConditions
            );
        }

        //  6. Game Condition Event Handling
        private void HandleConditionStateChanged(GameConditionKey conditionKey, bool value)
        {
            if (!this.IsReady) return;
            if (this.Profile == null) return;
            if (!this.Profile.HasOpeningConditions) return;

            foreach (GameConditionRequirementEntry requirement in this.Profile.OpeningConditions)
            {
                if (requirement == null) continue;
                if (requirement.ConditionKey != conditionKey) continue;

                this.RefreshDoorState();
                return;
            }
        }
        private void BindGameConditionController()
        {
            GameConditionController controller = this.GameConditions;

            if (_boundConditionController == controller) return;

            this.UnbindGameConditionController();

            _boundConditionController = controller;

            if (_boundConditionController != null)
            {
                _boundConditionController.ConditionStateChanged += this.HandleConditionStateChanged;
            }
        }
        private void UnbindGameConditionController()
        {
            if (_boundConditionController != null)
            {
                _boundConditionController.ConditionStateChanged -= this.HandleConditionStateChanged;
            }

            _boundConditionController = null;
        }

        //  7. Validation
        private bool IsValidBlockingCollider(Collider2D collider)
        {
            if (collider == null) return false;
            if (collider == this.GateAreaCollider) return false;
            if (collider.isTrigger) return false;

            return true;
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (_ceilingVisibilityController == null) _ceilingVisibilityController = this.GetComponent<EnvironmentDoorCeilingVisibilityController>();
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.BackgroundTilemap == null) Debug.LogError($"[{this.name}.{nameof(EnvironmentDoorController)}] Background Tilemap is missing.", this);
            if (this.ForegroundTilemap == null) Debug.LogError($"[{this.name}.{nameof(EnvironmentDoorController)}] Foreground Tilemap is missing.", this);

            if (this.BackgroundTilemap != null && this.BackgroundTilemap == this.ForegroundTilemap)
            {
                Debug.LogError($"[{this.name}.{nameof(EnvironmentDoorController)}] Background and Foreground Tilemaps must be different.", this);
            }

            if (this.RequiresBlockingColliders)
            {
                bool hasValidBlockingCollider = false;

                foreach (Collider2D blockingCollider in this.BlockingColliders)
                {
                    if (!this.IsValidBlockingCollider(blockingCollider)) continue;

                    hasValidBlockingCollider = true;
                    break;
                }

                if (!hasValidBlockingCollider)
                {
                    Debug.LogError($"[{this.name}.{nameof(EnvironmentDoorController)}] At least one valid Blocking Collider is required for this Door configuration.", this);
                }
            }

            if (this.GateAreaCollider == null)
            {
                Debug.LogError($"[{this.name}.{nameof(EnvironmentDoorController)}] Gate Area Collider is missing.", this);
                return;
            }
            if (!this.GateAreaCollider.isTrigger)   Debug.LogError($"[{this.name}.{nameof(EnvironmentDoorController)}] Gate Area Collider must be a trigger.", this);
            if (!this.GateAreaCollider.enabled)     Debug.LogError($"[{this.name}.{nameof(EnvironmentDoorController)}] Gate Area Collider must remain enabled.", this);

            if (this.CeilingVisibilityController != null && this.CeilingVisibilityController.gameObject != this.gameObject)
            {
                Debug.LogError($"[{this.name}.{nameof(EnvironmentDoorController)}] Ceiling Visibility Sub-Behaviour must be attached to the Door GameObject.", this);
            }
        }
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            this.CeilingVisibilityController?.Bind(this);
        }
        protected override void ValidateExternalReferences()
        {
            base.ValidateExternalReferences();

            if (this.Profile == null) return;

            bool requiresBlockingColliders = this.CanChangeState || this.Profile.HasOpeningConditions;
            if (requiresBlockingColliders && this.BlockingColliders.Count == 0)
            {
                Debug.LogError($"[{this.name}.{nameof(EnvironmentDoorController)}] Blocking Colliders are required.", this);
            }

            if (this.Profile.HasOpeningConditions)
            {
                foreach (GameConditionRequirementEntry requirement in this.Profile.OpeningConditions)
                {
                    if (requirement == null || requirement.ConditionKey == GameConditionKey.None)
                    {
                        Debug.LogError($"[{this.name}.{nameof(EnvironmentDoorController)}] Invalid Opening Condition.", this);
                    }
                }
            }

            if (this.TileEntries.Count == 0)
            {
                Debug.LogWarning($"[{this.name}.{nameof(EnvironmentDoorController)}] No door tile entries configured in profile '{this.Profile.name}'.", this);
                return;
            }

            HashSet<Vector3Int> configuredCells = new();

            foreach (EnvironmentDoorTileEntry entry in this.TileEntries)
            {
                if (entry == null)
                {
                    Debug.LogWarning($"[{this.name}.{nameof(EnvironmentDoorController)}] A door tile entry is null.", this);
                    continue;
                }

                if (!configuredCells.Add(entry.CellPosition))
                {
                    Debug.LogError($"[{this.name}.{nameof(EnvironmentDoorController)}] Duplicate door cell: {entry.CellPosition}.", this);
                }
            }
        }
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            _isReady = false;

            _requestedOpen = this.Profile != null && this.Profile.InitiallyOpen;

            _isLocked = !this.AreOpeningConditionsSatisfied();

            _isOpen = !this.IsLocked && (this.IsAlwaysOpen || _requestedOpen);
        }
        protected override void BindExternalReferences()
        {
            base.BindExternalReferences();

            this.BindGameConditionController();
        }
        protected override void InitializePregameplayState()
        {
            base.InitializePregameplayState();

            if (this.Profile == null) return;

            this.BindGameConditionController();

            _isReady = true;

            this.RefreshDoorState(forceRefresh: true);
        }
        protected override void InitializeGameplay()
        {
            base.InitializeGameplay();

            this.BindGameConditionController();
            this.RefreshDoorState();
        }
        protected override void UnbindExternalReferences()
        {
            this.UnbindGameConditionController();

            base.UnbindExternalReferences();
        }
        protected override void CleanupStates()
        {
            _isReady = false;

            this.OnDoorStateChanged = null;
            this.OnDoorLockStateChanged = null;
            this.PromptRefreshRequested = null;

            base.CleanupStates();
        }
    }
}
