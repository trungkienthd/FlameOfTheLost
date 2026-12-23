using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FlameOfTheLost
{
    public class CandidateLoadoutSubPanelPaginationHandler : CandidateLoadoutSubPanelSubBehaviourBase
    {
        // --- References ---
        [Header("References")]
        [SerializeField] private Button _buttonPrevious;
        [SerializeField] private Button _buttonNext;
        [SerializeField] private TMP_Text _textPageCurrent;
        [SerializeField] private TMP_Text _textPageMax;
        private Button ButtonPrevious => _buttonPrevious;
        private Button ButtonNext => _buttonNext;
        private TMP_Text TextPageCurrent => _textPageCurrent;
        private TMP_Text TextPageMax => _textPageMax;

        // --- Configs ---
        [Header("Configs")]
        [SerializeField, Min(1)] private int _slotsPerPage = 9;
        [SerializeField, Min(1)] private int _maxSupportedPages = 99;
        public int SlotsPerPage => Mathf.Max(1, _slotsPerPage);
        public int MaxSupportedPages => Mathf.Max(1, _maxSupportedPages);

        // --- Runtime ---
        public int CurrentPageNumber { get; private set; } = 1;

        public int CurrentPageIndex => this.CurrentPageNumber - 1;

        public int MaxPageNumber { get; private set; } = 1;

        // --- Events ---
        public event Action<int> OnCurrentPageChanged;

        // --- Public APIs ---
        public void SetTotalCountAndReset(int totalCount)
        {
            int pageCount = Mathf.CeilToInt(Mathf.Max(0, totalCount) / (float)this.SlotsPerPage);

            if (pageCount > this.MaxSupportedPages)
            {
                Debug.LogWarning($"[{this.gameObject.name}.{nameof(CandidateLoadoutSubPanelPaginationHandler)}] Candidate pages exceeded the supported limit ({this.MaxSupportedPages}). Some candidates will not be visible.", this);
            }

            this.MaxPageNumber = Mathf.Clamp(pageCount, 1, this.MaxSupportedPages);

            this.CurrentPageNumber = 1;

            this.RefreshVisuals();
        }

        public void ResetPagination()
        {
            this.CurrentPageNumber = 1;
            this.MaxPageNumber = 1;

            this.RefreshVisuals();
        }

        // --- Helpers ---
        //  1. Navigation
        private void HandlePreviousClicked()
        {
            if (!this.IsBound) return;

            this.TryChangePage(this.CurrentPageNumber - 1);
        }
        private void HandleNextClicked()
        {
            if (!this.IsBound) return;

            this.TryChangePage(this.CurrentPageNumber + 1);
        }

        private void TryChangePage(int pageNumber)
        {
            if (pageNumber < 1) return;
            if (pageNumber > this.MaxPageNumber) return;
            if (pageNumber == this.CurrentPageNumber) return;

            this.CurrentPageNumber = pageNumber;

            this.RefreshVisuals();

            this.OnCurrentPageChanged?.Invoke(this.CurrentPageNumber);
        }

        //  2. Visuals
        private void RefreshVisuals()
        {
            if (this.TextPageCurrent != null)
            {
                this.TextPageCurrent.text = this.CurrentPageNumber.ToString();
            }

            if (this.TextPageMax != null)
            {
                this.TextPageMax.text = this.MaxPageNumber.ToString();
            }

            if (this.ButtonPrevious != null)
            {
                this.ButtonPrevious.interactable = this.CurrentPageNumber > 1;
            }

            if (this.ButtonNext != null)
            {
                this.ButtonNext.interactable = this.CurrentPageNumber < this.MaxPageNumber;
            }
        }

        //  3. Event Binding
        private void BindButtonEvents()
        {
            if (this.ButtonPrevious != null)
            {
                this.ButtonPrevious.onClick.RemoveListener(this.HandlePreviousClicked);
                this.ButtonPrevious.onClick.AddListener(this.HandlePreviousClicked);
            }

            if (this.ButtonNext != null)
            {
                this.ButtonNext.onClick.RemoveListener(this.HandleNextClicked);
                this.ButtonNext.onClick.AddListener(this.HandleNextClicked);
            }
        }

        private void UnbindButtonEvents()
        {
            if (this.ButtonPrevious != null)
            {
                this.ButtonPrevious.onClick.RemoveListener(this.HandlePreviousClicked);
            }

            if (this.ButtonNext != null)
            {
                this.ButtonNext.onClick.RemoveListener(this.HandleNextClicked);
            }
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.ButtonPrevious == null)
            {
                Transform found = this.transform.Find("ButtonPrevious");
                if (found != null) _buttonPrevious = found.GetComponent<Button>();
            }

            if (this.ButtonNext == null)
            {
                Transform found = this.transform.Find("ButtonNext");
                if (found != null) _buttonNext = found.GetComponent<Button>();
            }

            if (this.TextPageCurrent == null)
            {
                Transform found = this.transform.Find("TextPageCurrent");
                if (found != null) _textPageCurrent = found.GetComponent<TMP_Text>();
            }

            if (this.TextPageMax == null)
            {
                Transform found = this.transform.Find("TextPageMax");
                if (found != null) _textPageMax = found.GetComponent<TMP_Text>();
            }
        }

        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.ButtonPrevious     == null) Debug.LogError($"[{this.gameObject.name}.{nameof(CandidateLoadoutSubPanelPaginationHandler)}] Missing ButtonPrevious.",    this);
            if (this.ButtonNext         == null) Debug.LogError($"[{this.gameObject.name}.{nameof(CandidateLoadoutSubPanelPaginationHandler)}] Missing ButtonNext.",        this);
            if (this.TextPageCurrent    == null) Debug.LogError($"[{this.gameObject.name}.{nameof(CandidateLoadoutSubPanelPaginationHandler)}] Missing TextPageCurrent.",   this);
            if (this.TextPageMax        == null) Debug.LogError($"[{this.gameObject.name}.{nameof(CandidateLoadoutSubPanelPaginationHandler)}] Missing TextPageMax.",       this);
        }
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            this.BindButtonEvents();
        }
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            this.ResetPagination();
        }
        protected override void UnbindInternalReferences()
        {
            this.UnbindButtonEvents();

            base.UnbindInternalReferences();
        }
    }
}