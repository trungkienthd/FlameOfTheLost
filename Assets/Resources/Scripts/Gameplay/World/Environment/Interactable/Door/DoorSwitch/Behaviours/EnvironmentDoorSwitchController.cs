using System;
using UnityEngine;

namespace FlameOfTheLost
{
    public class EnvironmentDoorSwitchController : FOTLWorldObjectProfileBehaviour<EnvironmentDoorSwitchProfile>,
        IPlayerInteractable,
        IPlayerInteractionPromptSource,
        IPlayerInteractionPromptRefreshNotifier
    {
        // --- Data / Configs ---
        public int InteractionPromptPriority => this.Profile != null
            ? this.Profile.InteractionPromptPriority
            : 0;

        // --- References ---
        [Header("References (EnvironmentDoorSwitchController)")]
        //  1. Door
        [SerializeField] private EnvironmentDoorController _targetDoorController;
        private EnvironmentDoorController TargetDoorController => _targetDoorController;

        private SpriteRenderer SwitchSpriteRenderer => this.VisualSpriteRenderer;

        // --- Runtime ---
        private bool _interactionEnabled;
        public bool InteractionEnabled => _interactionEnabled;

        // --- Events ---
        public event Action PromptRefreshRequested;

        // --- Public APIs ---
        //  1. IPlayerInteractable Implementation
        public bool CanInteract(GameObject interactor)
        {
            if (!this.isActiveAndEnabled) return false;
            if (this.Profile == null) return false;
            if (!this.InteractionEnabled) return false;
            if (interactor == null) return false;

            if (this.TargetDoorController == null) return false;
            if (!this.TargetDoorController.isActiveAndEnabled) return false;
            if (this.TargetDoorController.Profile == null) return false;
            if (!this.TargetDoorController.IsReady) return false;

            // Door Type safeguard.
            if (!this.TargetDoorController.CanChangeState) return false;

            // Gate position safeguard.
            if (!this.IsInteractorGatePositionAllowed(interactor)) return false;


            return true;
        }
        public bool TryInteract(GameObject interactor)
        {
            if (!this.CanInteract(interactor)) return false;

            if (this.TargetDoorController.IsLocked)
            {
                this.TargetDoorController.ShowLockedMessage();
                return false;
            }

            bool didToggle = this.TargetDoorController.TryToggle();
            if (!didToggle && this.TargetDoorController.IsLocked)
            {
                this.TargetDoorController.ShowLockedMessage();
            }

            return didToggle;
        }

        //  2. IPlayerInteractionPromptSource Implementation
        public bool CanShowInteractionPrompt(GameObject interactor)
        {
            return this.CanInteract(interactor);
        }
        public string GetInteractionPromptText(GameObject interactor)
        {
            if (!this.CanShowInteractionPrompt(interactor)) return string.Empty;

            if (this.TargetDoorController.IsLocked) return this.TargetDoorController.Profile.LockedPromptText;

            return this.TargetDoorController.IsOpen
                ? this.Profile.ClosePromptText
                : this.Profile.OpenPromptText;
        }

        //  3. Interaction State
        public void SetInteractionEnabled(bool enabled)
        {
            if (this.InteractionEnabled == enabled) return;

            _interactionEnabled = enabled;

            this.RequestPromptRefresh();
        }

        //  4. Gate Position
        public bool IsInteractorGatePositionAllowed(GameObject interactor)
        {
            if (this.Profile == null) return false;
            if (this.TargetDoorController == null) return false;
            if (interactor == null) return false;

            if (!this.TargetDoorController.TryGetGatePositionState(interactor, out EnvironmentDoorGatePositionState state))
            {
                return false;
            }

            return this.Profile.IsInteractionStateAllowed(state);
        }

        // --- Helpers ---
        //  1. Visual
        private void RefreshSwitchVisual()
        {
            if (this.Profile == null) return;
            if (this.SwitchSpriteRenderer == null) return;
            if (this.TargetDoorController == null) return;

            this.SwitchSpriteRenderer.sprite = this.Profile.GetSprite(this.TargetDoorController.IsOpen);
        }

        //  2. Event Handling
        private void HandleDoorStateChanged(bool isOpen)
        {
            this.RefreshSwitchVisual();
            this.RequestPromptRefresh();
        }
        private void HandleDoorLockStateChanged(bool isLocked)
        {
            this.RequestPromptRefresh();
        }

        private void RequestPromptRefresh()
        {
            this.PromptRefreshRequested?.Invoke();
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            _interactionEnabled = this.Profile != null && this.Profile.InitiallyInteractionEnabled;
        }
        protected override void InitializePregameplayState()
        {
            base.InitializePregameplayState();

            this.RefreshSwitchVisual();
        }
        protected override void ValidateExternalReferences()
        {
            base.ValidateExternalReferences();

            if (this.TargetDoorController == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(EnvironmentDoorSwitchController)}] {nameof(EnvironmentDoorController)} reference is missing.", this);
                return;
            }

            if (this.TargetDoorController.Profile != null && !this.TargetDoorController.CanChangeState)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(EnvironmentDoorSwitchController)}] The target door does not support state changes.", this);
            }
        }
        protected override void BindExternalReferences()
        {
            base.BindExternalReferences();

            if (this.TargetDoorController != null)
            {
                this.TargetDoorController.OnDoorStateChanged += this.HandleDoorStateChanged;
                this.TargetDoorController.OnDoorLockStateChanged += this.HandleDoorLockStateChanged;
            }
        }
        protected override void UnbindExternalReferences()
        {
            if (this.TargetDoorController != null)
            {
                this.TargetDoorController.OnDoorStateChanged -= this.HandleDoorStateChanged;
                this.TargetDoorController.OnDoorLockStateChanged -= this.HandleDoorLockStateChanged;
            }

            base.UnbindExternalReferences();
        }
        protected override void CleanupStates()
        {
            this.PromptRefreshRequested = null;

            base.CleanupStates();
        }
    }
}
