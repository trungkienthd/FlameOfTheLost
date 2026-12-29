using System;
using UnityEngine;

namespace FlameOfTheLost
{
    public class PlayerCarryLoadoutController : PlayerBehaviourBase, 
        ICharacterRefreshable,
        ICharacterDeathDisableable,
        ISaveDataHandler<PlayerCarryLoadoutSaveData>
    {
        // --- References ---
        private InventoryController InventoryController => this.CharacterRootController.InventoryController;
        private CharacterCombatLoadoutController PlayerCombatLoadoutController => this.CharacterRootController.CombatLoadoutController;

        // --- Runtime ---
        //  1. Equipped Slot
        [Header("Runtime - Equipped Carrying Entry")]
        [SerializeField] private InventoryItemEntry _equippedCarriableEntry = null;
        public InventoryItemEntry EquippedCarriableItemEntry
        {
            get => _equippedCarriableEntry;
            private set => _equippedCarriableEntry = value;
        }

        //  3. Runtime Carrying State
        [Header("Runtime - Carrying State")]
        [SerializeField] private bool _isCarryingCarriableItem;
        public bool IsCarryingCarriableItem
        {
            get => _isCarryingCarriableItem;
            private set => _isCarryingCarriableItem = value;
        }

        //  4. Combat Loadout State
        public bool IsInAttackWindow => this.PlayerCombatLoadoutController.IsInAttackWindow;
        public bool IsLoadoutSwapLocked => this.PlayerCombatLoadoutController.IsLoadoutSwapLocked;

        //  5. Death Disable State (Runtime)
        [Header("Runtime - Death Disable")]
        [SerializeField] private bool _isDeathDisabled;
        public bool IsDeathDisabled
        {
            get => _isDeathDisabled;
            private set => _isDeathDisabled = value;
        }

        //  6. Blocking
        private bool IsCarryActionBlocked => this.IsDeathDisabled || this.CharacterRootController?.IsIncapacitated == true;

        // --- Events ---
        public event Action<InventoryItemEntry> OnEquippedCarriableItemChanged;
        public event Action<InventoryItemEntry> OnCarriableItemEquipped;
        public event Action<InventoryItemEntry> OnCarriableItemUnequipped;
        public event Action<bool> OnCarriableItemCarryingStateChanged;

        // --- Public APIs ---
        //  1. Queries
        //      1.1. Equipped Item Type Queries
        public CharacterCarryItemType GetCharacterCarryItemType()
        {
            if (this.IsDeathDisabled) return CharacterCarryItemType.None;
            if (!this.TryGetCarriableItemFromEntry(this.EquippedCarriableItemEntry, out CarriableItemProfile carriableItem)) return CharacterCarryItemType.None;

            if (this.EquippedCarriableItemEntry == null)
            {
                return CharacterCarryItemType.None;
            }
            else if (carriableItem is LightSourceProfile)
            {
                return CharacterCarryItemType.LightSource;
            }
            else if (carriableItem is KeyItemProfile)
            {
                return CharacterCarryItemType.KeyItem;
            }

            return CharacterCarryItemType.None;
        }

        //      1.2. Light Source Queries
        public LightSourceType GetCurrentLightSourceType()
        {
            if (this.IsDeathDisabled) return LightSourceType.None;
            if (!this.TryGetCarriableItemFromEntry(this.EquippedCarriableItemEntry, out CarriableItemProfile carriableItem)) return LightSourceType.None;
           
            CharacterCarryItemType currentCarryingItemType = this.GetCharacterCarryItemType();
            if (currentCarryingItemType != CharacterCarryItemType.LightSource) return LightSourceType.None;

            return (carriableItem as LightSourceProfile).LightSourceType;
        }

        //  1.3. Actively Carried Item Queries
        public bool TryGetActivelyCarriedItemEntry(out InventoryItemEntry entry)
        {
            entry = null;

            if (this.IsDeathDisabled) return false;
            if (!this.IsCarryingCarriableItem) return false;

            if (!this.IsCarriableItemEntryValid( this.EquippedCarriableItemEntry)) return false;

            if (!this.EquippedCarriableItemEntry.Equipped) return false;

            entry = this.EquippedCarriableItemEntry;

            return true;
        }
        public bool TryGetActivelyCarriedItem(out CarriableItemProfile carriableItem)
        {
            carriableItem = null;

            if (!this.TryGetActivelyCarriedItemEntry(out InventoryItemEntry entry)) return false;

            return this.TryGetCarriableItemFromEntry(entry, out carriableItem);
        }
        public bool IsActivelyCarryingItem(CarriableItemProfile requiredItem)
        {
            if (requiredItem == null) return false;

            if (!this.TryGetActivelyCarriedItem(out CarriableItemProfile carriedItem)) return false;

            return carriedItem == requiredItem;
        }

        //  2. Actions
        //      2.1. Replace Equipped Carriable Item
        public bool TryReplaceEquippedCarriableItemEntry(InventoryItemEntry newCarriableEntry, out InventoryItemEntry removedCarriableEntry)
        {
            removedCarriableEntry = null;

            if (this.IsCarryActionBlocked) return false;

            if (this.IsInAttackWindow)
            {
                //Debug.Log($"[{this.gameObject.name}.{nameof(PlayerCarryLoadoutController)}] {nameof(TryReplaceEquippedCarriableItemEntry)} blocked: Attack window is active.");
                return false;
            }
            if (this.IsLoadoutSwapLocked)
            {
                //Debug.Log($"[{this.gameObject.name}.{nameof(PlayerCarryLoadoutController)}] {nameof(TryReplaceEquippedCarriableItemEntry)} blocked: CannotSwapLoadout flag is active.");
                return false;
            }

            if (!this.IsCarriableItemEntryValid(newCarriableEntry)) return false;
            if (newCarriableEntry.Equipped && !UnityEngine.Object.ReferenceEquals(this.EquippedCarriableItemEntry, newCarriableEntry)) return false;

            InventoryItemEntry previousEntry = this.EquippedCarriableItemEntry;
            this.SetEquippedCarriableItemEntry(newCarriableEntry);

            if (previousEntry != null)
            {
                removedCarriableEntry = previousEntry;
                this.OnCarriableItemUnequipped?.Invoke(previousEntry);
            }

            this.OnCarriableItemEquipped?.Invoke(newCarriableEntry);
            this.OnEquippedCarriableItemChanged?.Invoke(this.EquippedCarriableItemEntry);
            return true;
        }
        //      2.2. Unequip Carriable Item
        public bool TryUnequipCarriableEntry()
        {
            if (this.IsCarryActionBlocked) return false;

            if (this.IsInAttackWindow)
            {
                //Debug.Log($"[{this.gameObject.name}.{nameof(PlayerCarryLoadoutController)}] {nameof(TryUnequipCarriableEntry)} blocked: Attack window is active.");
                return false;
            }
            if (this.IsLoadoutSwapLocked)
            {
                //Debug.Log($"[{this.gameObject.name}.{nameof(PlayerCarryLoadoutController)}] {nameof(TryUnequipCarriableEntry)} blocked: CannotSwapLoadout flag is active.");
                return false;
            }

            if (!this.IsCarriableItemEntryValid(this.EquippedCarriableItemEntry)) return false;

            InventoryItemEntry previousItem = this.EquippedCarriableItemEntry;
            this.SetEquippedCarriableItemEntry(null);

            this.TrySetCarriableItemCarryingState(false);

            this.OnCarriableItemUnequipped?.Invoke(previousItem);
            this.OnEquippedCarriableItemChanged?.Invoke(this.EquippedCarriableItemEntry);
            return true;
        }

        //      2.3. Set Carrying State
        public bool TrySetCarriableItemCarryingState(bool isCarrying)
        {
            if (this.IsCarryActionBlocked)
            {
                if (this.IsCarryingCarriableItem)
                {
                    this.SetCarriableItemCarryingStateInternal(false);
                }

                return !isCarrying;
            }

            if (isCarrying && !this.IsCarriableItemEntryValid(this.EquippedCarriableItemEntry)) return false;

            return this.SetCarriableItemCarryingStateInternal(isCarrying);
        }

        //  2.4. Consume Actively Carried Item
        public bool TryConsumeActivelyCarriedItem(CarriableItemProfile requiredItem)
        {
            if (this.IsCarryActionBlocked) return false;

            if (requiredItem == null) return false;
            if (this.InventoryController == null) return false;

            if (!this.TryGetActivelyCarriedItemEntry(out InventoryItemEntry consumedEntry)) return false;

            if (consumedEntry.Item != requiredItem) return false;

            // a. Clear the Carry Loadout before removing the entry. Inventory events should observe a consistent state.
            this.SetEquippedCarriableItemEntry(null);

            this.IsCarryingCarriableItem = false;

            // b. Remove the exact Inventory Entry.
            bool didRemove = this.InventoryController.TryRemoveFromEntry(consumedEntry, 1);
            if (!didRemove)
            {
                // Restore the previous state if removal failed.
                this.SetEquippedCarriableItemEntry(consumedEntry);

                this.IsCarryingCarriableItem = true;

                return false;
            }

            // c. Publish successful Carry Loadout changes.
            this.OnCarriableItemCarryingStateChanged?.Invoke(false);

            this.OnCarriableItemUnequipped?.Invoke(consumedEntry);

            this.OnEquippedCarriableItemChanged?.Invoke(this.EquippedCarriableItemEntry);

            return true;
        }

        //  3. Actively Carried Light Source Getter
        public bool TryGetActivelyCarriedLightSource(out LightSourceProfile lightSource)
        {
            lightSource = null;

            if (!this.TryGetActivelyCarriedItem(out CarriableItemProfile carriedItem)) return false;

            if (carriedItem is not LightSourceProfile profile) return false;

            if (profile.LightSourceType == LightSourceType.None) return false;

            lightSource = profile;

            return true;
        }

        //  4. ICharacterRefreshable implementation
        public int RefreshmentConfigurePriority => 45;
        public void RefreshCharacter(CharacterRefreshContext context)
        {
            this.IsDeathDisabled = false;

            this.SyncEquippedState();

            if (!this.IsCarriableItemEntryValid(this.EquippedCarriableItemEntry))
            {
                this.SetEquippedCarriableItemEntry(null);
            }

            this.SetCarriableItemCarryingStateInternal(false);

            this.OnEquippedCarriableItemChanged?.Invoke(this.EquippedCarriableItemEntry);
        }

        //  5. ICharacterDeathDisableable implementation
        public int DeathDisablePriority => 35;
        public void DisableAfterCharacterDeath(CharacterDeathContext context)
        {
            this.IsDeathDisabled = true;

            // Preserve equipped item, but stop actively carrying it.
            this.SetCarriableItemCarryingStateInternal(false);
        }

        //  6. ISaveDataHandler implementation
        public PlayerCarryLoadoutSaveData CaptureSaveData()
        {
            PlayerCarryLoadoutSaveData saveData = new();

            if (this.IsCarriableItemEntryValid(this.EquippedCarriableItemEntry))
            {
                this.EquippedCarriableItemEntry.EnsureRuntimeId();

                saveData.EquippedCarriableItemEntryId = this.EquippedCarriableItemEntry.RuntimeId;
            }

            return saveData;
        }
        public void RestoreSaveData(PlayerCarryLoadoutSaveData saveData)
        {
            this.SetCarriableItemCarryingStateInternal(false);

            // Clear the previously equipped entry.
            this.SetEquippedCarriableItemEntry(null);

            if (saveData == null || this.InventoryController == null)
            {
                this.OnEquippedCarriableItemChanged?.Invoke(null);
                return;
            }

            string entryId = saveData.EquippedCarriableItemEntryId;
            if (string.IsNullOrWhiteSpace(entryId))
            {
                this.OnEquippedCarriableItemChanged?.Invoke(null);
                return;
            }

            // Retrieve the restored inventory entry using its RuntimeId.
            InventoryItemEntry entry = this.InventoryController.GetEntryByRuntimeId(entryId);
            if (!this.IsCarriableItemEntryValid(entry))
            {
                this.OnEquippedCarriableItemChanged?.Invoke(null);
                return;
            }

            // Restore the equipped carriable item.
            this.SetEquippedCarriableItemEntry(entry);

            this.OnEquippedCarriableItemChanged?.Invoke(this.EquippedCarriableItemEntry);
        }

        // --- Helpers ---
        //  1. Carriable Item Entry Validation
        private bool IsCarriableItemEntryValid(InventoryItemEntry entry)
        {
            if (!this.TryGetCarriableItemFromEntry(entry, out _)) return false;
            if (entry.Quantity != 1) return false;
            if (!this.InventoryController.ContainsEntry(entry)) return false;

            return true;
        }

        //  2. Carriable Item Profile Retrieval
        private bool TryGetCarriableItemFromEntry(InventoryItemEntry carriableEntry, out CarriableItemProfile carriableItem)
        {
            carriableItem = null;

            if (this.InventoryController == null) return false;
            return this.InventoryController.TryGetCarriableItemFromEntry(carriableEntry, out carriableItem);
        }

        //  3. Equipped State of Carriable Item Entry Management
        private void SetEntryEquippedState(InventoryItemEntry entry, bool equipped)
        {
            if (entry == null) return;
            entry.Equipped = equipped;
        }

        private void SyncEquippedState()
        {
            if (this.InventoryController == null) return;
            if (this.EquippedCarriableItemEntry == null) return;

            this.SetEntryEquippedState(this.EquippedCarriableItemEntry, true);
        }

        private void SetEquippedCarriableItemEntry(InventoryItemEntry newCarriableEntry)
        {
            InventoryItemEntry oldEntry = this.EquippedCarriableItemEntry;
            if (UnityEngine.Object.ReferenceEquals(oldEntry, newCarriableEntry)) return;

            if (oldEntry != null)
            {
                this.SetEntryEquippedState(oldEntry, false);
            }

            this.EquippedCarriableItemEntry = newCarriableEntry;

            if (newCarriableEntry != null)
            {
                this.SetEntryEquippedState(newCarriableEntry, true);
            }
        }

        private bool SetCarriableItemCarryingStateInternal(bool isCarrying)
        {
            if (this.IsCarryingCarriableItem == isCarrying) return true;

            this.IsCarryingCarriableItem = isCarrying;

            this.OnCarriableItemCarryingStateChanged?.Invoke(this.IsCarryingCarriableItem);
            return true;
        }

        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            this.IsDeathDisabled = false;

            // Silent Awake-phase state normalization.
            this.IsCarryingCarriableItem = false;
        }
        protected override void InitializePregameplayState()
        {
            base.InitializePregameplayState();

            if (!this.IsCarriableItemEntryValid(this.EquippedCarriableItemEntry))
            {
                this.SetEquippedCarriableItemEntry(null);
            }
            else
            {
                this.SyncEquippedState();
            }

            this.SetCarriableItemCarryingStateInternal(false);
        }
    }
}
