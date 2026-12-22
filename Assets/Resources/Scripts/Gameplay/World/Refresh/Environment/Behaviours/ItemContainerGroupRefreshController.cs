using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public class ItemContainerGroupRefreshController : FOTLMonoBehaviour,
        IWorldRefreshable
    {
        // --- References ---
        //  1. Item Containers
        [Header("References - Item Containers")]
        [SerializeField] private List<ItemContainerController> _itemContainers = new();
        private IReadOnlyList<ItemContainerController> ItemContainers => _itemContainers;

        // --- Data / Configs ---
        //  1. World Refresh
        public int WorldRefreshPriority => 30;

        // --- Public APIs ---
        //  1. IWorldRefreshable
        public void RefreshWorldContent(WorldRefreshContext context)
        {
            this.RefreshItemContainers();
        }

        //  2. Item Container Refresh
        public void RefreshItemContainers()
        {
            if (this.ItemContainers == null) return;

            for (int i = 0; i < this.ItemContainers.Count; i++)
            {
                ItemContainerController itemContainer = this.ItemContainers[i];
                if (itemContainer == null) continue;

                itemContainer.RefreshInventory();
            }
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void ValidateExternalReferences()
        {
            base.ValidateExternalReferences();

            if (this.ItemContainers == null) return;

            HashSet<int> registeredContainerIds = new();

            for (int i = 0; i < this.ItemContainers.Count; i++)
            {
                ItemContainerController itemContainer = this.ItemContainers[i];

                if (itemContainer == null)
                {
                    Debug.LogWarning($"[{this.gameObject.name}.{this.GetType().Name}] ItemContainer reference at index {i} is missing.", this);
                    continue;
                }

                if (itemContainer.Id <= 0)
                {
                    Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] Invalid ItemContainer ID: {itemContainer.name}.", itemContainer);
                    continue;
                }

                if (!registeredContainerIds.Add(itemContainer.Id))
                {
                    Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] Duplicate ItemContainer ID: {itemContainer.Id}.", itemContainer);
                }
            }
        }
    }
}