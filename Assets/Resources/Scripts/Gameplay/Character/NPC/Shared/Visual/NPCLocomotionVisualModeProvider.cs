using UnityEngine;

namespace FlameOfTheLost
{
    public class NPCLocomotionVisualModeProvider : CharacterLocomotionVisualModeProviderBase,
        ICharacterRefreshable
    {
        // --- Runtime ---
        [Header("Runtime - Locomotion")]
        [SerializeField] private CharacterLocomotionMode _locomotionMode = CharacterLocomotionMode.Default;
        private CharacterLocomotionMode LocomotionMode => _locomotionMode;

        // --- Public APIs ---
        //  1. ICharacterLocomotionVisualModeProvider implementation
        public override CharacterLocomotionMode GetLocomotionMode()
        {
            return this.LocomotionMode;
        }

        //  2. Locomotion Mode
        public void SetLocomotionMode(CharacterLocomotionMode locomotionMode)
        {
            if (_locomotionMode == locomotionMode) return;

            _locomotionMode = locomotionMode;

            this.NotifyLocomotionVisualModeChanged();
        }

        //  3. ICharacterRefreshable implementation
        public int RefreshmentConfigurePriority => 40;
        public void RefreshCharacter(CharacterRefreshContext context)
        {
            this.SetLocomotionMode(CharacterLocomotionMode.Default);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            _locomotionMode = CharacterLocomotionMode.Default;
        }
    }
}