using System;
using UnityEngine;

namespace FlameOfTheLost
{
    public class NPCInteractionHandler : CharacterBehaviourControllerBase,
        IPlayerInteractable,
        IPlayerInteractionPromptSource,
        IPlayerInteractionPromptRefreshNotifier,
        ICharacterRefreshable
    {
        // --- References ---
        //  1. NPC Root
        private NPCRootController NPCRootController => this.CharacterRootController as NPCRootController;
        private NPCBrainController NPCBrainController => this.NPCRootController?.NPCBrainController;
        private NPCDialogueHandler DialogueHandler => this.NPCRootController?.DialogueHandler;

        //  2. Interaction Panel
        [Header("References - External")]
        [SerializeField] private NPCDialoguePanelController _dialoguePanelController;
        private NPCDialoguePanelController DialoguePanelController => _dialoguePanelController;

        //  3. Game Condition
        private GameConditionController _boundConditions;

        // --- Data / Configs ---
        //  1. Prompt Settings
        [Header("Configs - Prompt Settings")]
        [SerializeField] private int _interactionPromptPriority = 120;
        [SerializeField] private string _interactionVerb = "Talk to";
        public int InteractionPromptPriority => _interactionPromptPriority;
        private string InteractionVerb => _interactionVerb;

        // --- Runtime ---
        [Header("Runtime")]
        [SerializeField] private bool _isInteractionEnabled = true;
        public bool IsInteractionEnabled
        {
            get => _isInteractionEnabled;
            private set => _isInteractionEnabled = value;
        }

        // --- Events ---
        public event Action PromptRefreshRequested;

        // --- Public APIs ---
        //  1. IPlayerInteractable implementation

        public bool CanInteract(GameObject interactor)
        {
            if (!this.isActiveAndEnabled) return false;
            if (!this.IsInteractionEnabled) return false;

            if (this.NPCRootController == null) return false;
            if (this.NPCBrainController == null) return false;
            if (this.DialogueHandler == null) return false;
            if (this.DialoguePanelController == null) return false;

            if (!this.TryGetPlayer(interactor, out PlayerRootController player)) return false;

            return this.DialogueHandler.CanBeginConversation(player);
        }

        public bool TryInteract(GameObject interactor)
        {
            if (!this.CanInteract(interactor)) return false;

            if (!this.TryGetPlayer(interactor, out PlayerRootController player)) return false;

            if (!this.DialogueHandler.TryBeginConversation(player)) return false;

            this.DialoguePanelController.Open(this.NPCRootController, player);

            bool openedSuccessfully = this.DialoguePanelController.IsOpen && this.DialoguePanelController.CurrentNPC == this.NPCRootController && this.DialoguePanelController.CurrentPlayer == player;

            if (!openedSuccessfully)
            {
                this.DialogueHandler.EndConversation();
                return false;
            }

            return true;
        }

        //  2. IPlayerInteractionPromptSource implementation
        public bool CanShowInteractionPrompt(GameObject interactor)
        {
            return this.CanInteract(interactor);
        }

        public string GetInteractionPromptText(GameObject interactor)
        {
            string displayName = this.NPCRootController != null
                ? this.NPCRootController.DisplayName
                : this.gameObject.name;

            string verb = string.IsNullOrWhiteSpace(this.InteractionVerb)
                ? "Talk to"
                : this.InteractionVerb;

            return $"{verb} {displayName}";
        }

        //  3. Interaction Availability
        public void SetInteractionEnabled(bool isEnabled)
        {
            if (this.IsInteractionEnabled == isEnabled) return;

            this.IsInteractionEnabled = isEnabled;
            this.RequestPromptRefresh();
        }

        public void RequestPromptRefresh()
        {
            this.PromptRefreshRequested?.Invoke();
        }

        //  4. ICharacterRefreshable implementation
        public int RefreshmentConfigurePriority => 120;
        public void RefreshCharacter(CharacterRefreshContext context)
        {
            // Preserve externally configured availability.
            // Persistent quest conditions will govern this later.
            this.RequestPromptRefresh();
        }

        // --- Helpers ---

        private bool TryGetPlayer(GameObject interactor, out PlayerRootController player)
        {
            player = null;

            if (interactor == null) return false;

            player = interactor.GetComponentInParent<PlayerRootController>();

            return player != null;
        }

        private void HandleConditionStateChanged(GameConditionKey conditionKey, bool value)
        {
            this.RequestPromptRefresh();
        }
        private void HandleConversationStarted(PlayerRootController player)
        {
            this.RequestPromptRefresh();
        }
        private void HandleConversationEnded(PlayerRootController player)
        {
            this.RequestPromptRefresh();
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheExternalReferences()
        {
            base.CacheExternalReferences();

            if (this.DialoguePanelController != null) return;

            GameObject canvas = GameObject.Find("Canvas");
            if (canvas == null) return;

            _dialoguePanelController = canvas.GetComponentInChildren<NPCDialoguePanelController>(true);
        }
        protected override void ValidateExternalReferences()
        {
            base.ValidateExternalReferences();

            if (this.DialoguePanelController == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(NPCInteractionHandler)}] {nameof(NPCDialoguePanelController)} reference is missing.", this);
            }
        }

        protected override void BindExternalReferences()
        {
            base.BindExternalReferences();

            _boundConditions = GameConditionController.Instance;

            if (_boundConditions != null) _boundConditions.ConditionStateChanged += this.HandleConditionStateChanged;

            if (this.DialogueHandler != null)
            {
                this.DialogueHandler.ConversationStarted    += this.HandleConversationStarted;
                this.DialogueHandler.ConversationEnded      += this.HandleConversationEnded;
            }
        }
        protected override void UnbindExternalReferences()
        {
            if (_boundConditions != null)
            {
                _boundConditions.ConditionStateChanged -= this.HandleConditionStateChanged;
                _boundConditions = null;
            }

            if (this.DialogueHandler != null)
            {
                this.DialogueHandler.ConversationStarted    -= this.HandleConversationStarted;
                this.DialogueHandler.ConversationEnded      -= this.HandleConversationEnded;
            }

            base.UnbindExternalReferences();
        }
    }
}
