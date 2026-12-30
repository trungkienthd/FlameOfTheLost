using UnityEngine;

namespace FlameOfTheLost
{
    public sealed class GorVakhLocomotionVisualModeProvider : CharacterLocomotionVisualModeProviderBase, ICharacterRefreshable
    {
        // --- References ---
        private GorVakhBrainController GorVakhBrain => (this.CharacterRootController as BossRootController)?.BossBrainController as GorVakhBrainController;

        // --- Configs ---
        [Header("Configs - Locomotion Mode Mapping")]
        [SerializeField] private CharacterLocomotionMode _idleMode              = CharacterLocomotionMode.Default;
        [SerializeField] private CharacterLocomotionMode _alertMode             = CharacterLocomotionMode.Alert;
        [SerializeField] private CharacterLocomotionMode _chasingMode           = CharacterLocomotionMode.Alert;
        [SerializeField] private CharacterLocomotionMode _positioningMode       = CharacterLocomotionMode.Alert;
        [SerializeField] private CharacterLocomotionMode _preparingAttackMode   = CharacterLocomotionMode.PreAttack;
        [SerializeField] private CharacterLocomotionMode _executingComboMode    = CharacterLocomotionMode.Alert;
        [SerializeField] private CharacterLocomotionMode _recoveringMode        = CharacterLocomotionMode.Alert;
        [SerializeField] private CharacterLocomotionMode _dodgingMode           = CharacterLocomotionMode.Alert;
        [SerializeField] private CharacterLocomotionMode _incapacitatedMode     = CharacterLocomotionMode.Default;
        [SerializeField] private CharacterLocomotionMode _deadMode              = CharacterLocomotionMode.Default;

        // --- Runtime ---
        [Header("Runtime")]
        [SerializeField] private CharacterLocomotionMode _currentResolvedMode = CharacterLocomotionMode.Default;

        // --- Unity Callbacks ---
        private void Update()
        {
            if (!this.IsBound || !this.IsGameplayInitialized) return;

            this.ResolveCurrentModeAndNotifyIfChanged(false);
        }

        // --- Public APIs ---
        public override CharacterLocomotionMode GetLocomotionMode()
        {
            return _currentResolvedMode;
        }

        public int RefreshmentConfigurePriority => 92;
        public void RefreshCharacter(CharacterRefreshContext context)
        {
            this.ResolveCurrentModeAndNotifyIfChanged(true);
        }

        // --- Helpers ---
        private CharacterLocomotionMode ResolveLocomotionMode()
        {
            GorVakhBrainController brain = this.GorVakhBrain;
            if (brain == null) return _idleMode;

            return brain.CurrentAIState switch
            {
                GorVakhAIState.Idle             => _idleMode,
                GorVakhAIState.Alert            => _alertMode,
                GorVakhAIState.Chasing          => _chasingMode,
                GorVakhAIState.Positioning      => _positioningMode,
                GorVakhAIState.PreparingAttack  => _preparingAttackMode,
                GorVakhAIState.ExecutingCombo   => _executingComboMode,
                GorVakhAIState.Recovering       => _recoveringMode,
                GorVakhAIState.Dodging          => _dodgingMode,
                GorVakhAIState.Incapacitated    => _incapacitatedMode,
                GorVakhAIState.Dead             => _deadMode,

                _ => _idleMode
            };
        }

        private void ResolveCurrentModeAndNotifyIfChanged(bool forceNotify)
        {
            CharacterLocomotionMode nextMode = this.ResolveLocomotionMode();

            if (!forceNotify && _currentResolvedMode == nextMode) return;

            _currentResolvedMode = nextMode;

            this.NotifyLocomotionVisualModeChanged();
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void InitializeGameplay()
        {
            base.InitializeGameplay();

            if (!this.IsBound)
            {
                Debug.LogError($"[{this.CharacterName}.{this.GetType().Name}] Missing locomotion animation handler binding.", this);
                return;
            }

            if (this.GorVakhBrain == null)
            {
                Debug.LogError($"[{this.CharacterName}.{this.GetType().Name}] Missing {nameof(GorVakhBrainController)}.", this);
                return;
            }

            this.ResolveCurrentModeAndNotifyIfChanged(true);
        }
    }
}