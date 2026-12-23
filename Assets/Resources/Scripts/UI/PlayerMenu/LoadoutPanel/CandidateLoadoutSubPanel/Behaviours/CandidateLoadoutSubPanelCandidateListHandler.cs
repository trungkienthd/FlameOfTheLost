using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public class CandidateLoadoutSubPanelCandidateListHandler : CandidateLoadoutSubPanelSubBehaviourBase
    {
        // --- References ---
        [Header("References")]
        [SerializeField] private Transform _candidateListRoot;
        [SerializeField] private CandidateLoadoutSlotUIController _candidateSlotPrefab;
        private Transform CandidateListRoot => _candidateListRoot;
        private CandidateLoadoutSlotUIController CandidateSlotPrefab => _candidateSlotPrefab;

        // --- Configs ---
        [Header("Configs (Layout)")]
        [SerializeField, Min(1)] private int _columnCount = 3;
        [SerializeField] private Vector2 _startPosition = new Vector2(-225f, 240f);
        [SerializeField] private float _stepX = 150f;
        [SerializeField] private float _stepY = 150f;
        private int ColumnCount => Mathf.Max(1, _columnCount);
        private Vector2 StartPosition => _startPosition;
        private float StepX => _stepX;
        private float StepY => _stepY;

        // --- Runtime ---
        private readonly List<CandidateLoadoutSlotUIController> _spawnedSlots = new();

        private IReadOnlyList<CandidateLoadoutSlotUIController> SpawnedSlots => _spawnedSlots;

        // --- Events ---
        public event Action<CandidateLoadoutSlotUIController> OnCandidateSlotClicked;

        // --- Public APIs ---
        public void RefreshCurrentPage(CandidateLoadoutSelectionModeType mode, IReadOnlyList<object> candidates, int currentPageIndex, int slotsPerPage)
        {
            this.ClearSpawnedSlots();

            if (candidates == null) return;
            if (slotsPerPage <= 0) return;

            int safePageIndex = Mathf.Max(0, currentPageIndex);

            int startIndex = safePageIndex * slotsPerPage;

            int endIndexExclusive = Mathf.Min(startIndex + slotsPerPage, candidates.Count);

            for (int i = startIndex; i < endIndexExclusive; i++)
            {
                int localIndex = i - startIndex;

                CandidateLoadoutSlotUIController slot = this.CreateCandidateSlot(localIndex);
                if (slot == null) continue;

                this.BindCandidate(slot, mode, candidates[i]);

                slot.OnClicked += this.HandleCandidateSlotClicked;

                _spawnedSlots.Add(slot);
            }
        }

        public void ClearSpawnedSlots()
        {
            for (int i = 0; i < this.SpawnedSlots.Count; i++)
            {
                CandidateLoadoutSlotUIController slot = this.SpawnedSlots[i];
                if (slot == null) continue;

                slot.OnClicked -= this.HandleCandidateSlotClicked;

                // Prevent interaction and visual duplication while waiting for Unity's deferred destruction.
                slot.gameObject.SetActive(false);

                UnityEngine.Object.Destroy(slot.gameObject);
            }

            _spawnedSlots.Clear();
        }

        // --- Helpers ---
        //  1. Slot Creation
        private CandidateLoadoutSlotUIController CreateCandidateSlot(int localIndex)
        {
            if (this.CandidateSlotPrefab == null) return null;
            if (this.CandidateListRoot == null) return null;

            CandidateLoadoutSlotUIController instance = UnityEngine.Object.Instantiate(this.CandidateSlotPrefab, this.CandidateListRoot);

            RectTransform rectTransform = instance.GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = this.CalculateSlotPosition(localIndex);
            }

            instance.gameObject.SetActive(true);

            return instance;
        }

        private Vector2 CalculateSlotPosition(int localIndex)
        {
            int row = localIndex / this.ColumnCount;
            int column = localIndex % this.ColumnCount;

            float x = this.StartPosition.x + column * this.StepX;
            float y = this.StartPosition.y - row    * this.StepY;

            return new Vector2(x, y);
        }

        //  2. Content Binding
        private void BindCandidate(CandidateLoadoutSlotUIController slot, CandidateLoadoutSelectionModeType mode, object candidate)
        {
            if (slot == null) return;

            switch (mode)
            {
                case CandidateLoadoutSelectionModeType.ReplaceWeapon:
                    slot.BindWeapon(candidate as InventoryItemEntry);
                    break;

                case CandidateLoadoutSelectionModeType.ReplaceProjectile:
                    slot.BindProjectile(candidate as InventoryItemEntry);
                    break;

                case CandidateLoadoutSelectionModeType.ReplaceConsumableItem:
                    slot.BindConsumableItem(candidate as InventoryItemEntry);
                    break;

                case CandidateLoadoutSelectionModeType.ReplaceCarriableItem:
                    slot.BindCarriableItem(candidate as InventoryItemEntry);
                    break;

                case CandidateLoadoutSelectionModeType.ChangeWeaponSpecialSkill:
                    slot.BindSpecialSkill(candidate as SkillProfile);
                    break;

                default:
                    slot.Clear();
                    break;
            }
        }

        //  3. Events
        private void HandleCandidateSlotClicked(CandidateLoadoutSlotUIController slot)
        {
            if (!this.IsBound) return;
            if (slot == null) return;
            if (!_spawnedSlots.Contains(slot)) return;

            this.OnCandidateSlotClicked?.Invoke(slot);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.CandidateListRoot == null)
            {
                _candidateListRoot = this.transform;
            }
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.CandidateSlotPrefab == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(CandidateLoadoutSubPanelCandidateListHandler)}] {nameof(CandidateLoadoutSubPanelCandidateListHandler)} requires a candidate slot prefab.", this);
            }
        }
        protected override void CleanupStates()
        {
            this.ClearSpawnedSlots();

            base.CleanupStates();
        }
    }
}