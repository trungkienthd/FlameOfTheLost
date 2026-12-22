using UnityEngine;

namespace FlameOfTheLost
{
    [RequireComponent(typeof(ItemContainerInventoryHandler))]
    public class ItemContainerController : FOTLWorldObjectProfileBehaviour<ItemContainerProfile>,
        IPlayerInteractable,
        IPlayerInteractionPromptSource
    {
        // --- Data / Configs ---
        //  1. Prompt Settings
        [Header("Prompt Settings")]
        [SerializeField] private int _interactionPromptPriority = 100;
        public int InteractionPromptPriority => _interactionPromptPriority;

        // --- References ---
        //  1. Sub-Behaviours
        [Header("References - Sub-Behaviours")]
        [SerializeField] private ItemContainerInventoryHandler _inventoryHandler;
        private ItemContainerInventoryHandler InventoryHandler => _inventoryHandler;

        //  2. Other Behaviours
        [Header("References - Others")]
        [SerializeField] private InventoryController _inventoryController;
        [SerializeField] private ItemContainerPanelController _itemContainerPanelController;
        internal InventoryController InventoryController => _inventoryController;

        private ItemContainerPanelController ItemContainerPanelController => _itemContainerPanelController;

        // --- Public APIs ---
        //  1. Interaction
        public bool CanInteract(GameObject interactor)
        {
            if (interactor == null) return false;
            if (this.InventoryController == null) return false;
            if (this.InventoryHandler == null) return false;
            if (!this.InventoryHandler.IsInventoryReady) return false;

            InventoryController playerInventoryController = interactor.GetComponentInChildren<InventoryController>();

            return playerInventoryController != null;
        }

        public bool TryInteract(GameObject interactor)
        {
            if (!this.CanInteract(interactor)) return false;
            if (this.ItemContainerPanelController == null) return false;

            InventoryController playerInventoryController = interactor.GetComponentInChildren<InventoryController>();
            if (playerInventoryController == null) return false;

            this.ItemContainerPanelController.Open
            (
                sourceContainer: this,
                sourceInventoryController: this.InventoryController,
                playerInventoryController: playerInventoryController
            );

            return true;
        }

        //  2. Interaction Prompt
        public bool CanShowInteractionPrompt(GameObject interactor)
        {
            return this.CanInteract(interactor);
        }
        public string GetInteractionPromptText(GameObject interactor)
        {
            return $"Open {this.DisplayName}";
        }

        //  3. Inventory Refresh
        public void RefreshInventory()
        {
            // Close an open panel before invalidating its runtime entries.
            if (this.ItemContainerPanelController != null && this.ItemContainerPanelController.CurrentContainerCtrl == this)
            {
                this.ItemContainerPanelController.Close();
            }

            this.InventoryHandler?.RefreshInventory();
        }

        //  4. Item Collection
        public bool TryCollectItem(InventoryItemEntry entry, int quantity, InventoryController targetInventory)
        {
            if (this.InventoryHandler == null) return false;

            return this.InventoryHandler.TryCollectItem(entry, quantity, targetInventory);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.InventoryHandler == null) _inventoryHandler = this.GetComponent<ItemContainerInventoryHandler>();

            if (this.InventoryController == null) _inventoryController = this.GetComponentInChildren<InventoryController>(true);
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.InventoryHandler == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(ItemContainerController)}] {nameof(ItemContainerInventoryHandler)} is missing.", this);
            }

            if (this.InventoryController == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(ItemContainerController)}] {nameof(InventoryController)} is missing.", this);
            }
        }
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            this.InventoryHandler?.Bind(this);
        }
        protected override void CacheExternalReferences()
        {
            base.CacheExternalReferences();

            if (this.ItemContainerPanelController == null)
            {
                GameObject canvas = GameObject.Find("Canvas");
                if (canvas != null) _itemContainerPanelController = canvas.GetComponentInChildren<ItemContainerPanelController>(true);
            }
        }
        protected override void UnbindInternalReferences()
        {
            this.InventoryHandler?.Unbind(this);

            base.UnbindInternalReferences();
        }
    }
}