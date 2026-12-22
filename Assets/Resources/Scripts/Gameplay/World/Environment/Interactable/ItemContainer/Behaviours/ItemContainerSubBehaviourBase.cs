using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class ItemContainerSubBehaviourBase : FOTLSubBehaviour<ItemContainerController>
    {
        protected ItemContainerController ItemContainerController => this.BrainBehaviour;

        protected ItemContainerProfile Profile => this.ItemContainerController?.Profile;

        protected InventoryController InventoryController => this.ItemContainerController?.InventoryController;

        protected ItemContainerCollectionController CollectionController => ItemContainerCollectionController.Instance;
    }
}