using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public partial class CandidateLoadoutSubPanelController : LoadoutPanelSubBehaviourBase
    {
        // --- References ---
        //  1. Player
        private CharacterCombatLoadoutController PlayerCombatLoadoutController => this.LoadoutPanelController != null
            ? this.LoadoutPanelController.PlayerCombatLoadoutController
            : null;

        private PlayerCarryLoadoutController PlayerInteractionLoadoutController => this.LoadoutPanelController != null
            ? this.LoadoutPanelController.PlayerCarryLoadoutController
            : null;

        private InventoryController PlayerInventoryController => this.LoadoutPanelController != null
            ? this.LoadoutPanelController.PlayerInventoryController
            : null;

        //  2. Other Sub-Panels
        private EquippedLoadoutSubPanelController EquippedLoadoutSubPanelController => this.LoadoutPanelController != null
            ? this.LoadoutPanelController.EquippedLoadoutSubPanelController
            : null;

        //  3. Sub-Behaviours
        [Header("References (Sub-Behaviours)")]
        [SerializeField] private CandidateLoadoutSubPanelTitleHandler _titleHandler;
        [SerializeField] private CandidateLoadoutSubPanelCandidateListHandler _candidateListHandler;
        [SerializeField] private CandidateLoadoutSubPanelPaginationHandler _paginationHandler;
        private CandidateLoadoutSubPanelTitleHandler TitleHandler => _titleHandler;
        private CandidateLoadoutSubPanelCandidateListHandler CandidateListHandler => _candidateListHandler;
        private CandidateLoadoutSubPanelPaginationHandler PaginationHandler => _paginationHandler;

        // --- Runtime ---
        //  1. Candidates (Current)
        private readonly List<object> _currentCandidates = new();
        private IReadOnlyList<object> CurrentCandidates => _currentCandidates;

        //  2. Target Slot (Controller)
        private EquippedLoadoutSlotController _targetSlot;
        private EquippedLoadoutSlotController TargetSlot
        {
            get => _targetSlot;
            set => _targetSlot = value;
        }

        //  3. Selection Mode
        private CandidateLoadoutSelectionModeType _currentMode = CandidateLoadoutSelectionModeType.None;
        private CandidateLoadoutSelectionModeType CurrentMode
        {
            get => _currentMode;
            set => _currentMode = value;
        }

        // --- Public APIs ---
        public void HidePanel()
        {
            this.ResetSelectionState();

            this.TitleHandler?.HideAll();
            this.CandidateListHandler?.ClearSpawnedSlots();
            this.PaginationHandler?.ResetPagination();

            this.gameObject.SetActive(false);
        }

        public void ShowWeaponCandidates(EquippedLoadoutSlotController targetSlot)
        {
            if (targetSlot == null || this.PlayerInventoryController == null)
            {
                this.HidePanel();
                return;
            }

            IReadOnlyList<InventoryItemEntry> weaponEntries = this.PlayerInventoryController.AvailableWeaponEntries;
            this.ShowCandidates(targetSlot, CandidateLoadoutSelectionModeType.ReplaceWeapon, weaponEntries);
        }

        public void ShowProjectileCandidates(EquippedLoadoutSlotController targetSlot)
        {
            if (targetSlot == null || this.PlayerInventoryController == null)
            {
                this.HidePanel();
                return;
            }

            IReadOnlyList<InventoryItemEntry> projectileEntries = this.PlayerInventoryController.AvailableProjectileEntries;
            this.ShowCandidates(targetSlot, CandidateLoadoutSelectionModeType.ReplaceProjectile, projectileEntries);
        }

        public void ShowConsumableCandidates(EquippedLoadoutSlotController targetSlot)
        {
            if (targetSlot == null || this.PlayerInventoryController == null)
            {
                this.HidePanel();
                return;
            }

            IReadOnlyList<InventoryItemEntry> consumableEntries = this.PlayerInventoryController.AvailableConsumableItemEntries;
            this.ShowCandidates(targetSlot, CandidateLoadoutSelectionModeType.ReplaceConsumableItem, consumableEntries);
        }

        public void ShowCarriableCandidates(EquippedLoadoutSlotController targetSlot)
        {
            if (targetSlot == null || this.PlayerInventoryController == null)
            {
                this.HidePanel();
                return;
            }

            IReadOnlyList<InventoryItemEntry> carriableEntries = this.PlayerInventoryController.AvailableCarriableItemEntries;
            this.ShowCandidates(targetSlot, CandidateLoadoutSelectionModeType.ReplaceCarriableItem, carriableEntries);
        }

        public void ShowSpecialSkillCandidates(EquippedLoadoutSlotController targetSlot)
        {
            if (targetSlot == null || targetSlot.BoundWeaponEntry == null || this.PlayerInventoryController == null)
            {
                this.HidePanel();
                return;
            }

            IReadOnlyList<SkillProfile> skillCandidates = this.PlayerInventoryController.GetPossibleActiveSpecialSkillCandidates(targetSlot.BoundWeaponEntry);
            this.ShowCandidates(targetSlot, CandidateLoadoutSelectionModeType.ChangeWeaponSpecialSkill, skillCandidates);
        }

        // --- Helpers ---
        //  1. Event subscription
        private void SubscribeEvents()
        {
            if (this.PaginationHandler != null)
            {
                this.PaginationHandler.OnCurrentPageChanged -= this.HandleCurrentPageChanged;
                this.PaginationHandler.OnCurrentPageChanged += this.HandleCurrentPageChanged;
            }

            if (this.CandidateListHandler != null)
            {
                this.CandidateListHandler.OnCandidateSlotClicked -= this.HandleCandidateSlotClicked;
                this.CandidateListHandler.OnCandidateSlotClicked += this.HandleCandidateSlotClicked;
            }
        }

        private void UnsubscribeEvents()
        {
            if (this.PaginationHandler != null)
            {
                this.PaginationHandler.OnCurrentPageChanged -= this.HandleCurrentPageChanged;
            }

            if (this.CandidateListHandler != null)
            {
                this.CandidateListHandler.OnCandidateSlotClicked -= this.HandleCandidateSlotClicked;
            }
        }

        //  2. Display
        private void ShowCandidates<TCandidate>(EquippedLoadoutSlotController targetSlot, CandidateLoadoutSelectionModeType mode, IReadOnlyList<TCandidate> candidates)
        {
            if (!this.EnsureBound()) return;

            if (!this.LoadoutPanelController.isActiveAndEnabled) return;

            if (targetSlot == null)
            {
                this.HidePanel();
                return;
            }

            // Activate first so the internal Awake lifecycle completes before assigning the candidate state.
            this.gameObject.SetActive(true);

            this.TargetSlot = targetSlot;
            this.CurrentMode = mode;

            _currentCandidates.Clear();

            if (candidates != null)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    _currentCandidates.Add(candidates[i]);
                }
            }

            this.TitleHandler?.Refresh(this.CurrentMode);

            this.PaginationHandler?.SetTotalCountAndReset(this.CurrentCandidates.Count);

            this.RefreshCurrentPage();
        }

        private void RefreshCurrentPage()
        {
            if (this.CandidateListHandler == null || this.PaginationHandler == null) return;

            this.CandidateListHandler.RefreshCurrentPage(this.CurrentMode, this.CurrentCandidates, this.PaginationHandler.CurrentPageIndex, this.PaginationHandler.SlotsPerPage);
        }

        private void HandleCurrentPageChanged(int pageNumber)
        {
            this.RefreshCurrentPage();
        }

        //  3. Reset Selection
        private void ResetSelectionState()
        {
            this.TargetSlot = null;
            this.CurrentMode = CandidateLoadoutSelectionModeType.None;

            _currentCandidates.Clear();
        }

        //  4. Actions
        private void HandleCandidateSlotClicked(CandidateLoadoutSlotUIController slot)
        {
            if (!this.EnsureBound()) return;
            if (!this.isActiveAndEnabled) return;
            if (slot == null || this.TargetSlot == null) return;

            bool success = this.TryApplyCandidate(slot);
            if (!success) return;

            this.EquippedLoadoutSubPanelController?.RefreshAll();

            if (this.CurrentMode == CandidateLoadoutSelectionModeType.ChangeWeaponSpecialSkill)
            {
                this.RefreshSpecialSkillCandidatesForCurrentTarget();
                return;
            }

            this.HidePanel();
        }

        private bool TryApplyCandidate(CandidateLoadoutSlotUIController slot)
        {
            switch (this.CurrentMode)
            {
                case CandidateLoadoutSelectionModeType.ReplaceWeapon:
                    return this.TryApplyWeaponCandidate(slot.BoundWeaponEntry);

                case CandidateLoadoutSelectionModeType.ReplaceProjectile:
                    return this.TryApplyProjectileCandidate(slot.BoundProjectileEntry);

                case CandidateLoadoutSelectionModeType.ReplaceConsumableItem:
                    return this.TryApplyConsumableCandidate(slot.BoundConsumableEntry);

                case CandidateLoadoutSelectionModeType.ReplaceCarriableItem:
                    return this.TryApplyCarriableCandidate(slot.BoundCarriableItem);

                case CandidateLoadoutSelectionModeType.ChangeWeaponSpecialSkill:
                    return this.TryApplySpecialSkillCandidate(slot.BoundSpecialSkill);
            }

            return false;
        }
        private bool TryApplyWeaponCandidate(InventoryItemEntry weaponEntry)
        {
            if (weaponEntry == null || this.TargetSlot == null || this.PlayerCombatLoadoutController == null) return false;
            if (this.TargetSlot.SlotType != LoadoutPanelSlotType.Weapon) return false;

            return this.PlayerCombatLoadoutController.TryReplaceEquippedWeaponEntry(this.TargetSlot.SlotIndex, weaponEntry, out _);
        }
        private bool TryApplyProjectileCandidate(InventoryItemEntry projectileEntry)
        {
            if (projectileEntry == null || this.TargetSlot == null || this.PlayerCombatLoadoutController == null) return false;
            if (this.TargetSlot.SlotType != LoadoutPanelSlotType.Projectile) return false;

            return this.PlayerCombatLoadoutController.TryReplaceEquippedProjectileEntry(this.TargetSlot.SlotIndex, projectileEntry, out _);
        }
        private bool TryApplyConsumableCandidate(InventoryItemEntry consumableEntry)
        {
            if (consumableEntry == null || this.TargetSlot == null || this.PlayerCombatLoadoutController == null) return false;
            if (this.TargetSlot.SlotType != LoadoutPanelSlotType.Consumable) return false;

            return this.PlayerCombatLoadoutController.TryReplaceEquippedConsumableItemEntry(this.TargetSlot.SlotIndex, consumableEntry, out _);
        }
        private bool TryApplyCarriableCandidate(InventoryItemEntry carriableEntry)
        {
            if (carriableEntry == null || this.TargetSlot == null || this.PlayerInteractionLoadoutController == null) return false;
            if (this.TargetSlot.SlotType != LoadoutPanelSlotType.CarriableItem) return false;

            return this.PlayerInteractionLoadoutController.TryReplaceEquippedCarriableItemEntry(carriableEntry, out _);
        }
        private bool TryApplySpecialSkillCandidate(SkillProfile skill)
        {
            if (skill == null || this.TargetSlot == null || this.PlayerCombatLoadoutController == null) return false;
            if (this.TargetSlot.BoundWeaponEntry == null) return false;

            return this.PlayerCombatLoadoutController.TrySetEquippedWeaponActiveSpecialSkill(this.TargetSlot.BoundWeaponEntry, skill);
        }

        private void RefreshSpecialSkillCandidatesForCurrentTarget()
        {
            if (this.TargetSlot == null || this.TargetSlot.BoundWeaponEntry == null || this.PlayerInventoryController == null)
            {
                this.HidePanel();
                return;
            }

            this.ShowSpecialSkillCandidates(this.TargetSlot);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.TitleHandler           == null) _titleHandler          = this.GetComponentInChildren<CandidateLoadoutSubPanelTitleHandler>(true);
            if (this.CandidateListHandler   == null) _candidateListHandler  = this.GetComponentInChildren<CandidateLoadoutSubPanelCandidateListHandler>(true);
            if (this.PaginationHandler      == null) _paginationHandler     = this.GetComponentInChildren<CandidateLoadoutSubPanelPaginationHandler>(true);
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.TitleHandler == null)
            {
                Debug.LogError($"{nameof(CandidateLoadoutSubPanelController)} requires a {nameof(CandidateLoadoutSubPanelTitleHandler)}.", this);
            }
            if (this.CandidateListHandler == null)
            {
                Debug.LogError($"{nameof(CandidateLoadoutSubPanelController)} requires a {nameof(CandidateLoadoutSubPanelCandidateListHandler)}.", this);
            }
            if (this.PaginationHandler == null)
            {
                Debug.LogError($"{nameof(CandidateLoadoutSubPanelController)} requires a {nameof(CandidateLoadoutSubPanelPaginationHandler)}.", this);
            }
        }
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            this.TitleHandler?.Bind(this);
            this.CandidateListHandler?.Bind(this);
            this.PaginationHandler?.Bind(this);

            this.SubscribeEvents();
        }
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            this.ResetSelectionState();
        }
        protected override void CleanupStates()
        {
            this.ResetSelectionState();

            base.CleanupStates();
        }
        protected override void UnbindInternalReferences()
        {
            this.UnsubscribeEvents();

            this.PaginationHandler?.Unbind(this);
            this.CandidateListHandler?.Unbind(this);
            this.TitleHandler?.Unbind(this);

            base.UnbindInternalReferences();
        }
    }
}