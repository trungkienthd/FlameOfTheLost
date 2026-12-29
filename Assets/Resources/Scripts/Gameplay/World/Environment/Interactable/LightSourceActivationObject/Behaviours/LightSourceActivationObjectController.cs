using System;
using UnityEngine;

namespace FlameOfTheLost
{
    public class LightSourceActivationObjectController : FOTLWorldObjectProfileBehaviour<LightSourceActivationObjectProfile>,
        IPlayerHoldInteractable,
        IPlayerInteractionPromptSource,
        IPlayerInteractionPromptRefreshNotifier
    {
        // --- Data / Configs ---
        //  1. Activation Condition
        [Header("Configs - Activation Condition")]
        [SerializeField] private GameConditionKey _activationConditionKey = GameConditionKey.None;
        public GameConditionKey ActivationConditionKey => _activationConditionKey;

        //  2. Interaction Properties
        public PlayerInteractionType InteractionType => this.Profile != null
            ? this.Profile.InteractionType
            : PlayerInteractionType.Press;

        public float HoldDuration => this.Profile != null
            ? this.Profile.HoldDuration
            : 1f;

        public int InteractionPromptPriority => this.Profile != null
            ? this.Profile.InteractionPromptPriority
            : 0;

        // --- References ---
        //  1. Visual
        [Header("References - Activation Visual")]
        [SerializeField] private GameObject _activatedVisual;
        private GameObject ActivatedVisual => _activatedVisual;
        private GameConditionController GameConditions => GameConditionController.Instance;

        // --- Runtime ---
        private bool _isReady;

        public bool IsActivated => this.GameConditions != null && this.GameConditions.GetConditionState(this.ActivationConditionKey);

        // --- Events ---
        public event Action<LightSourceActivationObjectController> Activated;

        public event Action PromptRefreshRequested;

        // --- Public APIs ---
        //  1. Interaction
        public bool CanInteract(GameObject interactor)
        {
            if (!this.isActiveAndEnabled) return false;
            if (!this._isReady) return false;
            if (!this.HasValidConfiguration()) return false;
            if (this.IsActivated) return false;

            if (!this.TryGetCarryLoadoutController(interactor, out PlayerCarryLoadoutController carryLoadout)) return false;

            if (!carryLoadout.TryGetActivelyCarriedLightSource(out LightSourceProfile lightSource)) return false;

            return this.Profile.IsLightSourceAccepted(lightSource.LightSourceType);
        }
        public bool TryInteract(GameObject interactor)
        {
            if (!this.CanInteract(interactor)) return false;

            // a. Commit the authoritative activation state.
            this.GameConditions.SatisfyCondition(this.ActivationConditionKey);

            if (!this.IsActivated) return false;

            // b. Update the scene representation.
            this.RefreshActivationState();

            // c. Notify the activation group.
            this.Activated?.Invoke(this);

            return true;
        }
        public bool CanContinueHoldInteraction(GameObject interactor)
        {
            return this.CanInteract(interactor);
        }

        //  2. Interaction Prompt
        public bool CanShowInteractionPrompt(GameObject interactor)
        {
            return this.isActiveAndEnabled && _isReady && interactor != null && this.HasValidConfiguration();
        }
        public string GetInteractionPromptText(GameObject interactor)
        {
            if (this.IsActivated)
            {
                return $"{this.DisplayName} is activated.";
            }

            if (!this.TryGetCarryLoadoutController(interactor, out PlayerCarryLoadoutController carryLoadout))
            {
                return string.Empty;
            }

            if (!carryLoadout.TryGetActivelyCarriedLightSource(out LightSourceProfile lightSource))
            {
                return this.GetLightSourceRequirementPrompt();
            }

            if (!this.Profile.IsLightSourceAccepted(lightSource.LightSourceType))
            {
                return this.GetLightSourceRequirementPrompt();
            }

            return $"Activate {this.DisplayName}";
        }

        //  3. World State Reconciliation
        public void RefreshActivationState()
        {
            _isReady = this.HasValidConfiguration();

            if (this.ActivatedVisual != null)
            {
                this.ActivatedVisual.SetActive(_isReady && this.IsActivated);
            }

            this.PromptRefreshRequested?.Invoke();
        }

        //  4. Configuration Validation
        public bool HasValidConfiguration()
        {
            if (this.Profile == null) return false;

            if (!this.Profile.HasValidLightSourceRequirement) return false;

            if (this.ActivationConditionKey == GameConditionKey.None) return false;

            if (this.GameConditions == null || !this.GameConditions.HasValidConfiguration) return false;

            return this.GameConditions.ConditionStates.ContainsKey(this.ActivationConditionKey);
        }

        // --- Helpers ---
        //  1. Carry Loadout Retrieval
        private bool TryGetCarryLoadoutController(GameObject interactor,out PlayerCarryLoadoutController carryLoadout)
        {
            carryLoadout = null;

            if (interactor == null) return false;

            PlayerRootController player = interactor.GetComponent<PlayerRootController>();
            if (player == null) player = interactor.GetComponentInChildren<PlayerRootController>();
            if (player == null) return false;

            carryLoadout = player.CarryLoadoutController;

            return carryLoadout != null;
        }

        //  2. Requirement Prompt
        private string GetLightSourceRequirementPrompt()
        {
            if (this.Profile == null) return string.Empty;

            if (this.Profile.AcceptAnyLightSource)
            {
                return "Carry a light source to activate this object.";
            }

            return $"Requires: {string.Join(" or ", this.Profile.AcceptedLightSourceTypes)}";
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.ActivationConditionKey == GameConditionKey.None)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(LightSourceActivationObjectController)}] No activation condition assigned.", this);
            }

            if (this.Profile != null && !this.Profile.HasValidLightSourceRequirement)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(LightSourceActivationObjectController)}] Invalid LightSource requirement.", this);
            }

            if (this.ActivatedVisual == this.gameObject)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(LightSourceActivationObjectController)}] Activation visual must be a separate child.", this);
                _activatedVisual = null;
            }
        }
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            this._isReady = false;
        }
    }
}