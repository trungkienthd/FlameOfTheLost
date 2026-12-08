using System;
using UnityEngine;

namespace FlameOfTheLost
{
    public sealed class SirAldricLocomotionVisualModeProvider : CharacterBehaviourControllerBase,
          ICharacterLocomotionVisualModeProvider,
          ICharacterRefreshable
    {
        // --- References ---
        private SirAldricBrainController SirAldricBrainController
        {
            get
            {
                if (this.CharacterRootController
                    is not NPCRootController npcRootController)
                {
                    return null;
                }

                return npcRootController.NPCBrainController
                    as SirAldricBrainController;
            }
        }

        // --- Configs ---
        //  1. General
        [Header("Locomotion Mode Mapping - General")]
        [SerializeField]
        private CharacterLocomotionMode _defaultMode =
            CharacterLocomotionMode.Default;

        private CharacterLocomotionMode DefaultMode => _defaultMode;

        //  2. Non-Combat
        [Header("Locomotion Mode Mapping - Non-Combat")]
        [SerializeField]
        private CharacterLocomotionMode _imprisonedMode =
            CharacterLocomotionMode.Default;

        [SerializeField]
        private CharacterLocomotionMode _waitingForPlayerMode =
            CharacterLocomotionMode.Default;

        [SerializeField]
        private CharacterLocomotionMode _followingMode =
            CharacterLocomotionMode.Default;

        [SerializeField]
        private CharacterLocomotionMode _regroupingMode =
            CharacterLocomotionMode.Default;

        [SerializeField]
        private CharacterLocomotionMode _conversingMode =
            CharacterLocomotionMode.Talking;

        [SerializeField]
        private CharacterLocomotionMode _assistingPuzzleMode =
            CharacterLocomotionMode.Default;

        [SerializeField]
        private CharacterLocomotionMode _restingMode =
            CharacterLocomotionMode.Default;

        private CharacterLocomotionMode ImprisonedMode
            => _imprisonedMode;

        private CharacterLocomotionMode WaitingForPlayerMode
            => _waitingForPlayerMode;

        private CharacterLocomotionMode FollowingMode
            => _followingMode;

        private CharacterLocomotionMode RegroupingMode
            => _regroupingMode;

        private CharacterLocomotionMode ConversingMode
            => _conversingMode;

        private CharacterLocomotionMode AssistingPuzzleMode
            => _assistingPuzzleMode;

        private CharacterLocomotionMode RestingMode
            => _restingMode;

        //  3. Combat
        [Header("Locomotion Mode Mapping - Combat")]
        [SerializeField]
        private CharacterLocomotionMode _alertMode =
            CharacterLocomotionMode.Alert;

        [SerializeField]
        private CharacterLocomotionMode _chasingMode =
            CharacterLocomotionMode.Alert;

        [SerializeField]
        private CharacterLocomotionMode _positioningMode =
            CharacterLocomotionMode.Alert;

        [SerializeField]
        private CharacterLocomotionMode _normalAttackingMode =
            CharacterLocomotionMode.Alert;

        [SerializeField]
        private CharacterLocomotionMode _specialAttackingMode =
            CharacterLocomotionMode.Alert;

        [SerializeField]
        private CharacterLocomotionMode _recoveringMode =
            CharacterLocomotionMode.Alert;

        [SerializeField]
        private CharacterLocomotionMode _retreatingMode =
            CharacterLocomotionMode.Alert;

        private CharacterLocomotionMode AlertMode
            => _alertMode;

        private CharacterLocomotionMode ChasingMode
            => _chasingMode;

        private CharacterLocomotionMode PositioningMode
            => _positioningMode;

        private CharacterLocomotionMode NormalAttackingMode
            => _normalAttackingMode;

        private CharacterLocomotionMode SpecialAttackingMode
            => _specialAttackingMode;

        private CharacterLocomotionMode RecoveringMode
            => _recoveringMode;

        private CharacterLocomotionMode RetreatingMode
            => _retreatingMode;

        //  4. Hostile
        [Header("Locomotion Mode Mapping - Hostile")]
        [SerializeField]
        private CharacterLocomotionMode _hostileAlertMode =
            CharacterLocomotionMode.Alert;

        private CharacterLocomotionMode HostileAlertMode
            => _hostileAlertMode;

        //  5. Terminal
        [Header("Locomotion Mode Mapping - Terminal")]
        [SerializeField]
        private CharacterLocomotionMode _deadMode =
            CharacterLocomotionMode.Default;

        private CharacterLocomotionMode DeadMode
            => _deadMode;

        // --- Runtime ---
        [Header("Runtime")]
        [SerializeField]
        private CharacterLocomotionMode _currentResolvedMode =
            CharacterLocomotionMode.Default;

        private CharacterLocomotionMode CurrentResolvedMode
        {
            get => _currentResolvedMode;
            set => _currentResolvedMode = value;
        }

        // --- Events ---
        public event Action OnLocomotionVisualModeChanged;

        // --- Unity Callbacks ---
        private void OnEnable()
        {
            this.ResolveCurrentModeAndNotifyIfChanged(
                forceNotify: true
            );
        }

        private void Update()
        {
            this.ResolveCurrentModeAndNotifyIfChanged(
                forceNotify: false
            );
        }

        // --- Public APIs ---
        //  1. ICharacterLocomotionVisualModeProvider implementation
        public CharacterLocomotionMode GetLocomotionMode()
        {
            return this.CurrentResolvedMode;
        }

        public CharacterCarryItemType GetCarryItemType()
        {
            return CharacterCarryItemType.None;
        }

        public LightSourceType GetLightSourceType()
        {
            return LightSourceType.None;
        }

        //  2. ICharacterRefreshable implementation
        public int RefreshmentConfigurePriority => 92;

        public void RefreshCharacter(CharacterRefreshContext context)
        {
            this.ResolveCurrentModeAndNotifyIfChanged(
                forceNotify: true
            );
        }

        // --- Helpers ---
        //  1. Mode Synchronization
        private void ResolveCurrentModeAndNotifyIfChanged(
            bool forceNotify
        )
        {
            CharacterLocomotionMode nextMode =
                this.ResolveLocomotionMode();

            if (!forceNotify &&
                this.CurrentResolvedMode == nextMode)
            {
                return;
            }

            this.CurrentResolvedMode = nextMode;

            this.OnLocomotionVisualModeChanged?.Invoke();
        }

        //  2. Mode Resolution
        private CharacterLocomotionMode ResolveLocomotionMode()
        {
            SirAldricBrainController brain =
                this.SirAldricBrainController;

            if (brain == null)
            {
                return this.DefaultMode;
            }

            return brain.CurrentAIState switch
            {
                // General
                SirAldricAIState.None
                    => this.DefaultMode,

                // Non-combat
                SirAldricAIState.Imprisoned
                    => this.ImprisonedMode,

                SirAldricAIState.WaitingForPlayer
                    => this.WaitingForPlayerMode,

                SirAldricAIState.Following
                    => this.FollowingMode,

                SirAldricAIState.Regrouping
                    => this.RegroupingMode,

                SirAldricAIState.Conversing
                    => this.ConversingMode,

                SirAldricAIState.AssistingPuzzle
                    => this.AssistingPuzzleMode,

                SirAldricAIState.Resting
                    => this.RestingMode,

                // Combat
                SirAldricAIState.Alert
                    => this.AlertMode,

                SirAldricAIState.Chasing
                    => this.ChasingMode,

                SirAldricAIState.Positioning
                    => this.PositioningMode,

                SirAldricAIState.NormalAttacking
                    => this.NormalAttackingMode,

                SirAldricAIState.SpecialAttacking
                    => this.SpecialAttackingMode,

                SirAldricAIState.Recovering
                    => this.RecoveringMode,

                SirAldricAIState.Retreating
                    => this.RetreatingMode,

                // Hostile
                SirAldricAIState.HostileAlert
                    => this.HostileAlertMode,

                // Terminal
                SirAldricAIState.Dead
                    => this.DeadMode,

                // Fallback
                _ => this.DefaultMode,
            };
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.SirAldricBrainController == null)
            {
                Debug.LogError(
                    $"[{this.CharacterName}." +
                    $"{nameof(SirAldricLocomotionVisualModeProvider)}] " +
                    $"{nameof(SirAldricBrainController)} reference is missing.",
                    this
                );
            }
        }

        protected override void InitializeGameplay()
        {
            base.InitializeGameplay();

            this.ResolveCurrentModeAndNotifyIfChanged(
                forceNotify: true
            );
        }
    }
}