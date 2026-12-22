using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public sealed class ItemContainerInventoryHandler : ItemContainerSubBehaviourBase
    {
        // --- Runtime ---
        public bool IsInventoryReady { get; private set; }

        // --- Public APIs ---
        //  1. Inventory Refresh
        public bool RefreshInventory()
        {
            this.IsInventoryReady = false;

            if (!this.EnsureBound()) return false;
            if (!this.ValidateInventoryConfiguration()) return false;

            List<InventoryItemEntry> runtimeEntries = new();

            foreach (ItemContainerItemEntry entry in this.Profile.InitialItems)
            {
                if (entry == null) continue;
                if (entry.Item == null) continue;
                if (entry.Quantity <= 0) continue;

                int remainingQuantity = this.CalculateRemainingQuantity(entry);
                if (remainingQuantity <= 0) continue;

                runtimeEntries.Add
                (
                    new InventoryItemEntry
                    {
                        Item = entry.Item,
                        Quantity = remainingQuantity,
                        Equipped = false
                    }
                );
            }

            this.InventoryController.InitializeInventory
            (
                maximumEntryCount: this.Profile.MaximumEntryCount,
                sourceEntries: runtimeEntries
            );

            this.IsInventoryReady = true;

            return true;
        }

        //  2. Item Collection
        public bool TryCollectItem(InventoryItemEntry runtimeEntry, int quantity, InventoryController targetInventory)
        {
            if (!this.EnsureBound()) return false;
            if (!this.IsInventoryReady) return false;

            if (this.InventoryController == null) return false;
            if (this.CollectionController == null) return false;
            if (targetInventory == null) return false;

            if (runtimeEntry == null) return false;
            if (runtimeEntry.Item == null) return false;
            if (quantity <= 0) return false;

            if (!this.InventoryController.ContainsEntry(runtimeEntry)) return false;

            if (runtimeEntry.Quantity < quantity) return false;

            ItemContainerItemEntry configuredEntry = this.FindConfiguredEntry(runtimeEntry.Item);

            if (configuredEntry == null) return false;

            // a. Renewable items need no collection record.
            if (configuredEntry.RefreshType == ItemContainerItemRefreshType.Renewable)
            {
                return this.InventoryController.TryTransferItemTo
                (
                    sourceEntry: runtimeEntry,
                    quantity: quantity,
                    targetInventory: targetInventory
                );
            }

            // b. Non-renewable items.
            int containerId = this.Profile.Id;
            int itemId = configuredEntry.Item.Id;

            ItemContainerCollectionController collectionController = this.CollectionController;

            int collectedQuantity = collectionController.GetCollectedQuantity(containerId, itemId);

            int remainingQuantity = Mathf.Max(0, configuredEntry.Quantity - collectedQuantity);

            if (quantity > remainingQuantity) return false;

            int updatedCollectedQuantity = collectedQuantity + quantity;

            return this.InventoryController.TryTransferItemTo
            (
                sourceEntry: runtimeEntry,
                quantity: quantity,
                targetInventory: targetInventory,

                commitBeforeNotifications: () =>
                {
                    collectionController.SetCollectedQuantity
                    (
                        containerId,
                        itemId,
                        updatedCollectedQuantity
                    );
                }
            );
        }

        // --- Helpers ---
        //  1. Configured Item Lookup
        private ItemContainerItemEntry FindConfiguredEntry(ItemProfile item)
        {
            if (item == null) return null;
            if (this.Profile == null) return null;

            foreach (ItemContainerItemEntry entry in this.Profile.InitialItems)
            {
                if (entry == null) continue;
                if (entry.Item != item) continue;

                return entry;
            }

            return null;
        }

        //  2. Remaining Quantity
        private int CalculateRemainingQuantity(ItemContainerItemEntry entry)
        {
            if (entry.RefreshType == ItemContainerItemRefreshType.Renewable) return entry.Quantity;

            int collectedQuantity = this.CollectionController.GetCollectedQuantity(this.Profile.Id, entry.Item.Id);

            return Mathf.Max(0, entry.Quantity - collectedQuantity);
        }

        //  3. Validation
        private bool ValidateInventoryConfiguration()
        {
            if (this.Profile == null) return false;
            if (this.InventoryController == null) return false;
            if (this.Profile.Id <= 0) return false;
            if (this.Profile.InitialItems == null) return false;

            if (this.CollectionController == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] {nameof(ItemContainerCollectionController)} is missing.", this);
                return false;
            }

            HashSet<int> registeredItemIds = new();

            long requiredInventoryEntries = 0;

            foreach (ItemContainerItemEntry entry in this.Profile.InitialItems)
            {
                if (entry == null || entry.Item == null || entry.Item.Id <= 0 || entry.Quantity <= 0)
                {
                    Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] Invalid initial item configuration.", this);
                    return false;
                }

                if (entry.RefreshType != ItemContainerItemRefreshType.Renewable && entry.RefreshType != ItemContainerItemRefreshType.NonRenewable)
                {
                    Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] Invalid item refresh type.", this);
                    return false;
                }

                if (!registeredItemIds.Add(entry.Item.Id))
                {
                    Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] Duplicate ItemProfile ID: {entry.Item.Id}.", this);
                    return false;
                }

                int quantity = this.CalculateRemainingQuantity(entry);

                int stackSize = entry.Item.IsStackable
                    ? entry.Item.MaxStackSize
                    : 1;

                requiredInventoryEntries += ((long)quantity + stackSize - 1) / stackSize;
            }

            if (requiredInventoryEntries > this.Profile.MaximumEntryCount)
            {
                Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] ItemContainer capacity is insufficient.", this);
                return false;
            }

            return true;
        }

        // --- FOTLSubBehaviour Overrides ---
        protected override void OnUnbinding(ItemContainerController brainBehaviour)
        {
            this.IsInventoryReady = false;

            base.OnUnbinding(brainBehaviour);
        }
    }
}