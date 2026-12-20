namespace FlameOfTheLost
{
    public class PlayerLocomotionVisualModeProvider : CharacterLocomotionVisualModeProviderBase
    {
        // --- References ---
        private PlayerCarryLoadoutController PlayerCarryLoadoutController
        {
            get
            {
                if (this.CharacterRootController is not PlayerRootController playerRootController) return null;

                return playerRootController.CarryLoadoutController;
            }
        }

        private PlayerCarryLoadoutController _boundCarryLoadoutController;

        // --- Unity Callbacks ---
        private void OnEnable()
        {
            if (!this.IsGameplayInitialized || !this.IsBound) return;

            this.BindEvents();
            this.NotifyLocomotionVisualModeChanged();
        }
        private void OnDisable()
        {
            this.UnbindEvents();
        }

        // --- Public APIs ---
        public override CharacterLocomotionMode GetLocomotionMode()
        {
            if (this.PlayerCarryLoadoutController != null && this.PlayerCarryLoadoutController.IsCarryingCarriableItem) return CharacterLocomotionMode.Carry;

            return CharacterLocomotionMode.Default;
        }

        public override CharacterCarryItemType GetCarryItemType()
        {
            return this.PlayerCarryLoadoutController != null
                ? this.PlayerCarryLoadoutController.GetCharacterCarryItemType()
                : CharacterCarryItemType.None;
        }

        public override LightSourceType GetLightSourceType()
        {
            return this.PlayerCarryLoadoutController != null
                ? this.PlayerCarryLoadoutController.GetCurrentLightSourceType()
                : LightSourceType.None;
        }

        // --- Helpers ---
        //  1. Event Binding
        private void BindEvents()
        {
            PlayerCarryLoadoutController carryLoadoutController = this.PlayerCarryLoadoutController;

            if (_boundCarryLoadoutController == carryLoadoutController) return;

            this.UnbindEvents();

            if (carryLoadoutController == null) return;

            _boundCarryLoadoutController = carryLoadoutController;

            _boundCarryLoadoutController.OnCarriableItemCarryingStateChanged += this.OnCarryingStateChanged;
            _boundCarryLoadoutController.OnEquippedCarriableItemChanged += this.OnEquippedCarriableItemChanged;
        }
        private void UnbindEvents()
        {
            PlayerCarryLoadoutController carryLoadoutController = _boundCarryLoadoutController;

            _boundCarryLoadoutController = null;

            if (carryLoadoutController == null) return;

            carryLoadoutController.OnCarriableItemCarryingStateChanged -= this.OnCarryingStateChanged;
            carryLoadoutController.OnEquippedCarriableItemChanged -= this.OnEquippedCarriableItemChanged;
        }

        //  2. Event Callbacks
        private void OnCarryingStateChanged(bool isCarrying)
        {
            this.NotifyLocomotionVisualModeChanged();
        }
        private void OnEquippedCarriableItemChanged(InventoryItemEntry carriableEntry)
        {
            this.NotifyLocomotionVisualModeChanged();
        }

        // --- FOTLSubBehaviour Overrides ---
        protected override void OnBound(CharacterVisualLocomotionAnimationHandler locomotionAnimationHandler)
        {
            base.OnBound(locomotionAnimationHandler);

            if (this.IsGameplayInitialized && this.isActiveAndEnabled)
            {
                this.BindEvents();
            }
        }
        protected override void OnUnbinding(CharacterVisualLocomotionAnimationHandler locomotionAnimationHandler)
        {
            this.UnbindEvents();

            base.OnUnbinding(locomotionAnimationHandler);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void InitializeGameplay()
        {
            base.InitializeGameplay();

            if (!this.IsBound || !this.isActiveAndEnabled) return;

            this.BindEvents();
            this.NotifyLocomotionVisualModeChanged();
        }
    }
}