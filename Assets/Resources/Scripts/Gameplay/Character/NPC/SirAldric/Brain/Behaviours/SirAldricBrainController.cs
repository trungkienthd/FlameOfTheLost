using System;
using UnityEngine;

namespace FlameOfTheLost
{
    [RequireComponent(typeof(SirAldricCompanionHandler))]
    [RequireComponent(typeof(SirAldricCombatHandler))]
    public class SirAldricBrainController : NPCBrainController, 
        ICharacterRefreshable,
        ICharacterDeathDisableable
    {
        // --- Configs ---
        [Header("Configs - Companion Activation")]
        [SerializeField, Min(0.1f)] private float _playerActivationDistance = 3.5f;
        public float PlayerActivationDistance => _playerActivationDistance;

        // --- References ---
        //  1. Sub-Behaviours
        [Header("References - Sub-Behaviours")]
        [SerializeField] private SirAldricCompanionHandler  _companionHandler;
        [SerializeField] private SirAldricCombatHandler     _combatHandler;
        public SirAldricCompanionHandler    CompanionHandler    => _companionHandler;
        public SirAldricCombatHandler       CombatHandler       => _combatHandler;

        //  2. World / Character
        private GameConditionController _conditions;
        private PlayerRootController _player;
        private GameConditionController GameConditions => _conditions;
        public PlayerRootController Player => _player;

        private NPCInputHandler NPCInput => this.NPCRootController?.NPCInputHandler;
        private NPCDialogueHandler Dialogue => this.NPCRootController?.DialogueHandler;

        // --- Runtime ---
        //  0. Death
        [Header("Runtime - Death")]
        [SerializeField] private bool _isDeathDisabled;
        public bool IsDeathDisabled => _isDeathDisabled;

        //  1. Story
        [Header("Runtime - Story")]
        [SerializeField] private SirAldricStoryPhase _storyPhase = SirAldricStoryPhase.Imprisoned;
        public SirAldricStoryPhase StoryPhase => _storyPhase;

        //  2. AI
        [Header("Runtime - AI")]
        [SerializeField] private SirAldricAIState _currentAIState = SirAldricAIState.Imprisoned;
        public SirAldricAIState CurrentAIState => _currentAIState;

        //  3. Dialogue
        [Header("Runtime - Dialogue")]
        [SerializeField] private bool _wasConversationActive;

        //  4. Story-derived states
        public bool IsReleased =>
            this.StoryPhase == SirAldricStoryPhase.Released ||
            this.StoryPhase == SirAldricStoryPhase.PostBoss;

        public bool IsFollowing =>
            this.CurrentAIState == SirAldricAIState.Following ||
            this.CurrentAIState == SirAldricAIState.Regrouping;

        public bool IsAllied =>
            this.NPCRootController != null &&
            this.NPCRootController.Faction == CharacterFaction.Ally;

        public bool IsHostile =>
            this.NPCRootController != null &&
            this.NPCRootController.Faction == CharacterFaction.Enemy;

        public NPCHostilityResponseType EffectiveHostilityResponseType
        {
            get
            {
                if (this.IsDeathDisabled) return NPCHostilityResponseType.None;

                if (this.IsHostile) return NPCHostilityResponseType.None;

                if (!this.IsReleased) return NPCHostilityResponseType.DialogueOnly;

                if (this.StoryPhase == SirAldricStoryPhase.PostBoss) return NPCHostilityResponseType.BecomeHostile;

                return NPCHostilityResponseType.DialogueOnly;
            }
        }

        public bool IsAvailableForCombat =>
            !this.IsDeathDisabled &&
            this.IsReleased &&
            (
                this.IsFollowing || 
                this.CurrentAIState == SirAldricAIState.Alert || 
                this.CurrentAIState == SirAldricAIState.Chasing || 
                this.CurrentAIState == SirAldricAIState.Positioning || 
                this.CurrentAIState == SirAldricAIState.NormalAttacking || 
                this.CurrentAIState == SirAldricAIState.SpecialAttacking || 
                this.CurrentAIState == SirAldricAIState.Recovering || 
                this.CurrentAIState == SirAldricAIState.Retreating || 
                (this.IsHostile && this.CurrentAIState == SirAldricAIState.HostileAlert)
            );

        // --- Events ---
        public event Action<SirAldricStoryPhase> OnStoryPhaseChanged;
        public event Action<SirAldricAIState> OnAIStateChanged;

        // --- Unity Callbacks ---
        private void Update()
        {
            if (this.IsDeathDisabled) return;

            // Dialogue takes priority over Combat and Following.
            if (this.HandleConversationActivity()) return;

            // a. Activate companion when the Player approaches.
            if (this.CurrentAIState == SirAldricAIState.WaitingForPlayer)
            {
                this.TryActivateCompanion();
            }

            // b. Allow the dedicated Combat handler to process engagement and combat states.
            this.CombatHandler?.TickCombat();

            // c. Companion only processes its own states.
            this.CompanionHandler?.TickCompanion();
        }

        // --- Public APIs ---
        //      0.1. ICharacterRefreshable implementation
        public int RefreshmentConfigurePriority => 90;
        public void RefreshCharacter(CharacterRefreshContext context)
        {
            _isDeathDisabled = false;

            _wasConversationActive = false;

            this.RefreshWorldReferences();

            this.StopMovement();
            this.NPCInput?.SetAIInputEnabled(false);

            this.CombatHandler?.ResetCombatRuntime();
            this.CompanionHandler?.ResetCompanionRuntime();

            this.ResolveStoryFromConditions(resetActivity: true);

            this.SynchronizeAIInput();
        }

        //      0.2. ICharacterDeathDisableable implementation
        public int DeathDisablePriority => 25;
        public void DisableAfterCharacterDeath(CharacterDeathContext context)
        {
            if (this.IsDeathDisabled) return;

            _isDeathDisabled = true;

            _wasConversationActive = false;

            this.CombatHandler?.CancelCombat();

            this.CompanionHandler?.StopMovement();

            this.StopMovement();
            this.NPCInput?.SetAIInputEnabled(false);

            _currentAIState = SirAldricAIState.Dead;

            this.OnAIStateChanged?.Invoke(this.CurrentAIState);
        }

        //  1. AI State Management
        public void SetAIState(SirAldricAIState nextState)
        {
            if (this.IsDeathDisabled && nextState != SirAldricAIState.Dead) return;

            if (this.CurrentAIState == nextState)
            {
                this.SynchronizeAIInput();
                return;
            }

            SirAldricAIState previousState = this.CurrentAIState;

            this.StopMovement();

            bool wasCompanionControlled     = previousState == SirAldricAIState.Following || previousState  == SirAldricAIState.Regrouping;
            bool willBeCompanionControlled  = nextState     == SirAldricAIState.Following || nextState      == SirAldricAIState.Regrouping;
            if (wasCompanionControlled != willBeCompanionControlled)
            {
                this.CompanionHandler?.ResetCompanionRuntime();
            }

            _currentAIState = nextState;

            this.SynchronizeAIInput();

            this.OnAIStateChanged?.Invoke(nextState);
        }

        //  2. Companion Activation
        public bool TryActivateCompanion()
        {
            if (this.IsDeathDisabled) return false;

            if (!this.IsAllied) return false;

            if (this.CurrentAIState != SirAldricAIState.WaitingForPlayer) return false;

            if (this.Player == null) _player = UnityEngine.Object.FindFirstObjectByType<PlayerRootController>();
            if (this.Player == null) return false;
            if (this.Player.HPController != null && this.Player.HPController.IsDead) return false;

            if (this.NPCRootController == null) return false;

            float distance = Vector2.Distance(this.NPCRootController.transform.position, this.Player.transform.position);
            if (distance > this.PlayerActivationDistance) return false;

            this.SetAIState(SirAldricAIState.Following);

            return true;
        }

        //  3. World Refresh
        public void SynchronizeAfterWorldRestore()
        {
            if (this.IsDeathDisabled) return;

            this.RefreshWorldReferences();

            if (this.GameConditions == null)
            {
                Debug.LogError($"[{this.CharacterName}.{nameof(SirAldricBrainController)}] Cannot synchronize after World Refresh: GameConditionController is missing.", this);
                return;
            }

            _wasConversationActive = false;

            this.StopMovement();
            this.NPCInput?.SetAIInputEnabled(false);

            this.CombatHandler?.ResetCombatRuntime();
            this.CompanionHandler?.ResetCompanionRuntime();

            this.ResolveStoryFromConditions(resetActivity: true);

            this.SynchronizeAIInput();
        }

        // --- Helpers ---
        //  1. Dialogue
        private bool HandleConversationActivity()
        {
            bool isConversationActive = this.Dialogue != null && this.Dialogue.IsConversationActive;

            if (isConversationActive)
            {
                if (!_wasConversationActive)
                {
                    _wasConversationActive = true;

                    // Cancel an attack before the AI enters its conversation state.
                    this.NPCRootController?.CombatController?.OnAttackWindowInterrupt();

                    this.CombatHandler?.CancelCombat();
                    this.CompanionHandler?.StopMovement();

                    this.SetAIState(SirAldricAIState.Conversing);
                }

                return true;
            }

            if (_wasConversationActive)
            {
                _wasConversationActive = false;

                // Dialogue may modify quest conditions.
                this.ResolveStoryFromConditions(resetActivity: true);

                return true;
            }

            return false;
        }

        //  2. World References
        private void RefreshWorldReferences()
        {
            _player = UnityEngine.Object.FindFirstObjectByType<PlayerRootController>();

            this.BindGameConditions(GameConditionController.Instance);
        }
        private void BindGameConditions(GameConditionController conditions)
        {
            if (_conditions == conditions) return;

            if (_conditions != null) _conditions.ConditionStateChanged -= this.HandleConditionChanged;

            _conditions = conditions;

            if (_conditions != null) _conditions.ConditionStateChanged += this.HandleConditionChanged;
        }

        //  3. Story Condition Resolution
        private void ResolveStoryFromConditions(bool resetActivity)
        {
            if (this.IsDeathDisabled) return;
            if (this.GameConditions == null) return;
            if (this.NPCRootController == null) return;

            bool accepted       = this.GameConditions.GetConditionState(GameConditionKey.QuestAnOathUnbrokenAccepted);
            bool freed          = this.GameConditions.GetConditionState(GameConditionKey.QuestAnOathUnbrokenAldricFreed);
            bool completed      = this.GameConditions.GetConditionState(GameConditionKey.QuestAnOathUnbrokenCompleted);
            bool bossDefeated   = this.GameConditions.GetConditionState(GameConditionKey.ForgottenSanctumGorVakhDefeated);
            bool betrayed       = this.GameConditions.GetConditionState(GameConditionKey.SirAldricBetrayed);

            SirAldricStoryPhase nextPhase;

            if (!accepted)
            {
                nextPhase = SirAldricStoryPhase.Imprisoned;
            }
            else if (!freed)
            {
                nextPhase = SirAldricStoryPhase.AwaitingRelease;
            }
            else if (completed && bossDefeated)
            {
                nextPhase = SirAldricStoryPhase.PostBoss;
            }
            else
            {
                nextPhase = SirAldricStoryPhase.Released;
            }

            bool phaseChanged = this.StoryPhase != nextPhase;

            CharacterFaction nextFaction;

            if (betrayed)
            {
                nextFaction = CharacterFaction.Enemy;
            }
            else if (freed && accepted)
            {
                nextFaction = CharacterFaction.Ally;
            }
            else
            {
                nextFaction = CharacterFaction.None;
            }

            bool factionChanged = this.NPCRootController.Faction != nextFaction;

            bool mustResetActivity = phaseChanged || factionChanged || resetActivity;
            if (!mustResetActivity) return;

            // Stop any active attack before allegiance changes.
            if (phaseChanged || factionChanged)
            {
                this.NPCRootController.CombatController?.OnAttackWindowInterrupt();
            }

            this.CombatHandler?.CancelCombat();
            this.CompanionHandler?.StopMovement();

            this.StopMovement();

            // Now apply the new effective faction.
            if (factionChanged)
            {
                this.NPCRootController.SetRuntimeFaction(nextFaction);
            }

            _storyPhase = nextPhase;

            if (phaseChanged)
            {
                this.OnStoryPhaseChanged?.Invoke(nextPhase);
            }

            if (this.Dialogue != null && this.Dialogue.IsConversationActive)
            {
                this.SetAIState(SirAldricAIState.Conversing);
                return;
            }

            if (betrayed)
            {
                this.SetAIState(SirAldricAIState.HostileAlert);
                return;
            }

            switch (nextPhase)
            {
                case SirAldricStoryPhase.Imprisoned:
                case SirAldricStoryPhase.AwaitingRelease:
                    this.SetAIState(SirAldricAIState.Imprisoned);
                    break;

                case SirAldricStoryPhase.Released:
                    this.SetAIState(SirAldricAIState.WaitingForPlayer);
                    break;

                case SirAldricStoryPhase.PostBoss:
                    this.SetAIState(SirAldricAIState.Resting);
                    break;
            }
        }

        //  4. Condition Change Notification
        private void HandleConditionChanged(GameConditionKey key, bool value)
        {
            switch (key)
            {
                case GameConditionKey.QuestAnOathUnbrokenAccepted:
                case GameConditionKey.QuestAnOathUnbrokenAldricFreed:
                case GameConditionKey.QuestAnOathUnbrokenCompleted:
                case GameConditionKey.ForgottenSanctumGorVakhDefeated:
                case GameConditionKey.SirAldricBetrayed:
                    this.ResolveStoryFromConditions(resetActivity: false);
                    break;
            }
        }

        //  4. AI Input
        private bool ShouldEnableAIMovement(SirAldricAIState state)
        {
            return state switch
            {
                SirAldricAIState.Following      => true,
                SirAldricAIState.Regrouping     => true,
                SirAldricAIState.Chasing        => true,
                SirAldricAIState.Positioning    => true,
                _ => false
            };
        }
        private void SynchronizeAIInput()
        {
            if (this.NPCInput == null) return;

            bool enableMovement = !this.IsDeathDisabled && this.ShouldEnableAIMovement(this.CurrentAIState);

            this.NPCInput.SetAIInputEnabled(enableMovement);
        }
        private void StopMovement()
        {
            this.NPCInput?.ClearMoveInput();

            this.NPCRootController?.MovementHandler ?.SetAIMovementSpeedMultiplier(1f);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.CompanionHandler   == null) _companionHandler  = this.GetComponentInChildren<SirAldricCompanionHandler>(true);
            if (this.CombatHandler      == null) _combatHandler     = this.GetComponentInChildren<SirAldricCombatHandler>(true);
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.CompanionHandler   == null) Debug.LogError($"[{this.CharacterName}.{nameof(SirAldricBrainController)}] {nameof(SirAldricCompanionHandler)} is missing.", this);
            if (this.CombatHandler      == null) Debug.LogError($"[{this.CharacterName}.{nameof(SirAldricBrainController)}] {nameof(SirAldricCombatHandler)} is missing.", this);
        }
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            this.CompanionHandler?.Bind(this);
            this.CombatHandler?.Bind(this);
        }
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            _isDeathDisabled = false;

            _wasConversationActive = false;

            _storyPhase = SirAldricStoryPhase.Imprisoned;
            _currentAIState = SirAldricAIState.Imprisoned;

            this.CompanionHandler?.ResetCompanionRuntime();
            this.CombatHandler?.ResetCombatRuntime();

            this.NPCInput?.SetAIInputEnabled(false);
        }
        protected override void InitializeGameplay()
        {
            base.InitializeGameplay();

            this.RefreshWorldReferences();

            if (this.GameConditions == null)
            {
                Debug.LogError($"[{this.CharacterName}.{nameof(SirAldricBrainController)}] {nameof(GameConditionController)} missing.", this);
            }

            this.ResolveStoryFromConditions(true);

            this.SynchronizeAIInput();

            CharacterCombatLoadoutController loadout = this.NPCRootController?.CombatLoadoutController;
            if (loadout != null && loadout.ActiveEquippedRuntimeWeapon == null)
            {
                loadout.TryQuickEquipWeapon();
            }
        }
        protected override void UnbindInternalReferences()
        {
            this.CombatHandler?.Unbind(this);
            this.CompanionHandler?.Unbind(this);

            base.UnbindInternalReferences();
        }
        protected override void CleanupStates()
        {
            this.BindGameConditions(null);

            this.CombatHandler?.CancelCombat();
            this.CompanionHandler?.StopMovement();

            this.StopMovement();

            this.NPCInput?.SetAIInputEnabled(false);

            base.CleanupStates();
        }
    }
}