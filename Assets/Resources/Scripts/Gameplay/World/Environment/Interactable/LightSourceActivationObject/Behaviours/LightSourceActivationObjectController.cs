using System;
using System.Collections.Generic;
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
        public GameConditionKey ActivationConditionKey => this.Profile != null
            ? this.Profile.ActivationConditionKey
            : GameConditionKey.None;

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
        [Header("References - Visual")]
        [SerializeField] private Animator _animator;
        private Animator Animator => _animator;

        private RuntimeAnimatorController _baseAnimatorController;
        private AnimatorOverrideController _runtimeOverrideController;

        //  2. Game Conditions
        private GameConditionController GameConditions => GameConditionController.Instance;

        // --- Constants ---
        //  1. Placeholder Clip Names
        private const string INACTIVE_PLACEHOLDER_CLIP_NAME = "AClip_LSActObj_Generic_Inactive_Placeholder";
        private const string ACTIVATED_PLACEHOLDER_CLIP_NAME = "AClip_LSActObj_Generic_Activated_Placeholder";

        //  2. Animator IDs
        private static readonly int ActivatedID = UnityEngine.Animator.StringToHash("Activated");
        private static readonly int InactiveStateID = UnityEngine.Animator.StringToHash("Base Layer.Inactive");
        private static readonly int ActivatedStateID = UnityEngine.Animator.StringToHash("Base Layer.Activated");

        // --- Runtime ---
        private bool _isReady;

        public bool IsActivated => this.GameConditions != null && this.GameConditions.GetConditionState(this.ActivationConditionKey);

        // --- Events ---
        public event Action<LightSourceActivationObjectController> Activated;

        public event Action PromptRefreshRequested;

        // --- Unity Callbacks ---
        private void OnEnable()
        {
            this.RefreshVisualState(forceImmediate: true);
        }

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
            this.RefreshActivationState(forceImmediate: false);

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
        public void RefreshActivationState(bool forceImmediate = true)
        {
            _isReady = this.HasValidConfiguration();

            this.RefreshVisualState(forceImmediate);

            this.PromptRefreshRequested?.Invoke();
        }

        //  4. Configuration Validation
        public bool HasValidConfiguration()
        {
            if (this.Profile == null) return false;
            if (!this.Profile.HasValidLightSourceRequirement) return false;
            if (!this.Profile.HasValidAnimationClips) return false;

            if (this.Animator == null) return false;

            if (_runtimeOverrideController == null) return false;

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

        //  3. Animation Configuration
        private bool ConfigureAnimatorOverrides()
        {
            if (this.Animator == null) return false;
            if (this.Profile == null) return false;
            if (!this.Profile.HasValidAnimationClips) return false;

            if (_runtimeOverrideController != null) return true;

            if (_baseAnimatorController == null)
            {
                _baseAnimatorController = this.Animator.runtimeAnimatorController;
            }

            if (_baseAnimatorController == null) return false;

            AnimatorOverrideController overrideController = new AnimatorOverrideController(this._baseAnimatorController);

            List<KeyValuePair<AnimationClip, AnimationClip>> overrides = new(overrideController.overridesCount);

            overrideController.GetOverrides(overrides);

            bool inactivePlaceholderFound = false;
            bool activatedPlaceholderFound = false;

            for (int i = 0; i < overrides.Count; i++)
            {
                AnimationClip originalClip = overrides[i].Key;

                if (originalClip == null) continue;

                switch (originalClip.name)
                {
                    case LightSourceActivationObjectController.INACTIVE_PLACEHOLDER_CLIP_NAME:
                        overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(originalClip, this.Profile.InactiveAnimationClip);

                        inactivePlaceholderFound = true;

                        break;

                    case LightSourceActivationObjectController.ACTIVATED_PLACEHOLDER_CLIP_NAME:
                        overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(originalClip, this.Profile.ActivatedAnimationClip);

                        activatedPlaceholderFound = true;

                        break;
                }
            }

            if (!inactivePlaceholderFound || !activatedPlaceholderFound)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(LightSourceActivationObjectController)}] Required animation placeholders are missing.", this);

                UnityEngine.Object.Destroy(overrideController);
                return false;
            }

            overrideController.ApplyOverrides(overrides);

            _runtimeOverrideController = overrideController;

            this.Animator.runtimeAnimatorController = _runtimeOverrideController;

            return true;
        }

        private void RefreshVisualState(bool forceImmediate = false)
        {
            if (this.Animator == null) return;
            if (_runtimeOverrideController == null) return;
            if (!this.Animator.isActiveAndEnabled) return;

            bool isActivated = _isReady && this.IsActivated;

            this.Animator.SetBool(LightSourceActivationObjectController.ActivatedID, isActivated);

            if (!forceImmediate) return;

            int stateID = isActivated
                ? ActivatedStateID
                : InactiveStateID;

            this.Animator.Play(stateID, layer: 0, normalizedTime: 0f);

            this.Animator.Update(0f);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.Animator == null)
            {
                Transform visual = this.transform.Find("Visual");
                if (visual != null) _animator = visual.GetComponent<Animator>();
            }

            if (this.Animator != null)
            {
                this._baseAnimatorController =
                    this.Animator.runtimeAnimatorController;
            }
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.ActivationConditionKey == GameConditionKey.None)
            {
                Debug.LogError($"[{this.name}] No Activation Condition assigned.", this);
            }

            if (this.Profile != null)
            {
                if (!this.Profile.HasValidLightSourceRequirement)
                {
                    Debug.LogError($"[{this.gameObject.name}.{nameof(LightSourceActivationObjectController)}] Invalid LightSource requirement.", this);
                }

                if (!this.Profile.HasValidAnimationClips)
                {
                    Debug.LogError($"[{this.gameObject.name}.{nameof(LightSourceActivationObjectController)}] Missing activation animation clips.", this);
                }
            }

            if (this.Animator == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(LightSourceActivationObjectController)}] Missing Visual Animator.", this);
            }
            else if (this._baseAnimatorController == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(LightSourceActivationObjectController)}] Missing base Animator Controller.", this);
            }
        }
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            _isReady = false;
        }
        protected override void InitializePregameplayState()
        {
            base.InitializePregameplayState();

            if (!this.ConfigureAnimatorOverrides())
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(LightSourceActivationObjectController)}] Failed to configure Animator overrides.", this);
                return;
            }

            this.RefreshVisualState(forceImmediate: true);
        }
        protected override void CleanupStates()
        {
            if (_runtimeOverrideController != null)
            {
                if (this.Animator != null && this.Animator.runtimeAnimatorController == _runtimeOverrideController)
                {
                    this.Animator.runtimeAnimatorController = _baseAnimatorController;
                }

                UnityEngine.Object.Destroy(_runtimeOverrideController);

                _runtimeOverrideController = null;
            }

            base.CleanupStates();
        }
    }
}