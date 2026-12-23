using UnityEngine;

namespace FlameOfTheLost
{
    public class LoadoutPanelController : PlayerMenuPanelControllerBase
    {
        // --- References ---
        //  1. Sub-behaviours
        [Header("References - Sub-Behaviour")]
        [SerializeField] private LoadoutPanelBackgroundClickClearAreaHandler _backgroundClickClearAreaHandler;
        [SerializeField] private EquippedLoadoutSubPanelController _equippedLoadoutSubPanelController;
        [SerializeField] private CandidateLoadoutSubPanelController _candidateLoadoutSubPanelController;
        private LoadoutPanelBackgroundClickClearAreaHandler BackgroundClickClearAreaHandler => _backgroundClickClearAreaHandler;
        internal EquippedLoadoutSubPanelController EquippedLoadoutSubPanelController => _equippedLoadoutSubPanelController;
        internal CandidateLoadoutSubPanelController CandidateLoadoutSubPanelController => _candidateLoadoutSubPanelController;

        //  2. Player
        [Header("References - Player")]
        [SerializeField] private PlayerRootController _playerRootController;
        private PlayerRootController PlayerRootController => _playerRootController;

        internal CharacterCombatLoadoutController PlayerCombatLoadoutController => this.PlayerRootController != null
            ? this.PlayerRootController.CombatController?.CombatLoadoutController
            : null;

        internal PlayerCarryLoadoutController PlayerCarryLoadoutController => this.PlayerRootController != null
            ? this.PlayerRootController.CarryLoadoutController
            : null;

        internal InventoryController PlayerInventoryController => this.PlayerRootController != null
            ? this.PlayerRootController.InventoryController
            : null;

        // --- Public APIs ---
        public override void ShowPanel()
        {
            this.CachePlayerReference();

            base.ShowPanel();

            if (this.EquippedLoadoutSubPanelController != null)
            {
                this.EquippedLoadoutSubPanelController
                    .gameObject.SetActive(true);

                this.EquippedLoadoutSubPanelController
                    .ClearSelection();
            }

            this.CandidateLoadoutSubPanelController?.HidePanel();
        }

        public override void HidePanel()
        {
            if (!this.IsPanelShown) return;

            this.EquippedLoadoutSubPanelController?.ClearSelection();
            this.CandidateLoadoutSubPanelController?.HidePanel();

            base.HidePanel();
        }

        // --- Helpers ---
        private void CachePlayerReference()
        {
            if (this.PlayerRootController != null) return;

            GameObject player = GameObject.Find("Player");
            if (player != null) _playerRootController = player.GetComponent<PlayerRootController>();
        }


        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.BackgroundClickClearAreaHandler == null)
            {
                _backgroundClickClearAreaHandler = this.GetComponentInChildren<LoadoutPanelBackgroundClickClearAreaHandler>(true);
            }

            if (this.EquippedLoadoutSubPanelController == null)
            {
                _equippedLoadoutSubPanelController = this.GetComponentInChildren<EquippedLoadoutSubPanelController>(true);
            }

            if (this.CandidateLoadoutSubPanelController == null)
            {
                _candidateLoadoutSubPanelController = this.GetComponentInChildren<CandidateLoadoutSubPanelController>(true);
            }
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.BackgroundClickClearAreaHandler == null)
            {
                Debug.LogError($"{nameof(LoadoutPanelController)} requires a {nameof(LoadoutPanelBackgroundClickClearAreaHandler)}.", this);
            }

            if (this.EquippedLoadoutSubPanelController == null)
            {
                Debug.LogError($"{nameof(LoadoutPanelController)} requires an {nameof(EquippedLoadoutSubPanelController)}.", this);
            }

            if (this.CandidateLoadoutSubPanelController == null)
            {
                Debug.LogError($"{nameof(LoadoutPanelController)} requires a {nameof(CandidateLoadoutSubPanelController)}.", this);
            }
        }
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            this.BackgroundClickClearAreaHandler?.Bind(this);
            this.EquippedLoadoutSubPanelController?.Bind(this);
            this.CandidateLoadoutSubPanelController?.Bind(this);
        }
        protected override void CacheExternalReferences()
        {
            base.CacheExternalReferences();

            this.CachePlayerReference();
        }
        protected override void ValidateExternalReferences()
        {
            base.ValidateExternalReferences();

            if (this.PlayerRootController == null)
            {
                Debug.LogError($"{nameof(LoadoutPanelController)} requires a {nameof(PlayerRootController)}.", this);
                return;
            }
            if (this.PlayerCombatLoadoutController == null)
            {
                Debug.LogError($"{nameof(LoadoutPanelController)} requires a {nameof(CharacterCombatLoadoutController)}.", this);
            }
            if (this.PlayerCarryLoadoutController == null)
            {
                Debug.LogError($"{nameof(LoadoutPanelController)} requires a {nameof(PlayerCarryLoadoutController)}.", this);
            }
            if (this.PlayerInventoryController == null)
            {
                Debug.LogError($"{nameof(LoadoutPanelController)} requires an {nameof(InventoryController)}.", this);
            }
        }
        protected override void UnbindInternalReferences()
        {
            this.CandidateLoadoutSubPanelController?.Unbind(this);
            this.EquippedLoadoutSubPanelController?.Unbind(this);
            this.BackgroundClickClearAreaHandler?.Unbind(this);

            base.UnbindInternalReferences();
        }
    }
}