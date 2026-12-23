using UnityEngine;

namespace FlameOfTheLost
{
    public class CandidateLoadoutSubPanelTitleHandler : CandidateLoadoutSubPanelSubBehaviourBase
    {
        // --- References ---
        [Header("References (Titles)")]
        [SerializeField] private GameObject _titleReplaceWeapon;
        [SerializeField] private GameObject _titleReplaceProjectile;
        [SerializeField] private GameObject _titleReplaceConsumableItem;
        [SerializeField] private GameObject _titleReplaceCarriableItem;
        [SerializeField] private GameObject _titleReplaceSpecialSkill;
        private GameObject TitleReplaceWeapon           => _titleReplaceWeapon;
        private GameObject TitleReplaceProjectile       => _titleReplaceProjectile;
        private GameObject TitleReplaceConsumableItem   => _titleReplaceConsumableItem;
        private GameObject TitleReplaceCarriableItem    => _titleReplaceCarriableItem;
        private GameObject TitleReplaceSpecialSkill     => _titleReplaceSpecialSkill;


        // --- Public APIs ---
        public void Refresh(CandidateLoadoutSelectionModeType mode)
        {
            this.SetTitleActive(this.TitleReplaceWeapon,            mode == CandidateLoadoutSelectionModeType.ReplaceWeapon);
            this.SetTitleActive(this.TitleReplaceProjectile,        mode == CandidateLoadoutSelectionModeType.ReplaceProjectile);
            this.SetTitleActive(this.TitleReplaceConsumableItem,    mode == CandidateLoadoutSelectionModeType.ReplaceConsumableItem);
            this.SetTitleActive(this.TitleReplaceCarriableItem,     mode == CandidateLoadoutSelectionModeType.ReplaceCarriableItem);
            this.SetTitleActive(this.TitleReplaceSpecialSkill,      mode == CandidateLoadoutSelectionModeType.ChangeWeaponSpecialSkill);
        }

        public void HideAll()
        {
            this.Refresh(CandidateLoadoutSelectionModeType.None);
        }

        // --- Helpers ---
        private void SetTitleActive(GameObject title, bool isActive)
        {
            if (title == null) return;

            title.SetActive(isActive);
        }

        private void CacheTitleReference(ref GameObject title, string objectName)
        {
            if (title != null) return;

            Transform found = this.transform.Find(objectName);
            if (found != null)
            {
                title = found.gameObject;
            }
        }

        private void ValidateTitleReference(GameObject title, string objectName)
        {
            if (title != null) return;

            Debug.LogError($"{nameof(CandidateLoadoutSubPanelTitleHandler)} requires {objectName}.", this);
        }


        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            this.CacheTitleReference(ref _titleReplaceWeapon,           "Title_ReplaceWeapon");
            this.CacheTitleReference(ref _titleReplaceProjectile,       "Title_ReplaceProjectile");
            this.CacheTitleReference(ref _titleReplaceConsumableItem,   "Title_ReplaceConsumableItem");
            this.CacheTitleReference(ref _titleReplaceCarriableItem,    "Title_ReplaceCarriableItem");
            this.CacheTitleReference(ref _titleReplaceSpecialSkill,     "Title_ReplaceSpecialSkill");
        }

        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            this.ValidateTitleReference(this.TitleReplaceWeapon,            "Title_ReplaceWeapon");
            this.ValidateTitleReference(this.TitleReplaceProjectile,        "Title_ReplaceProjectile");
            this.ValidateTitleReference(this.TitleReplaceConsumableItem,    "Title_ReplaceConsumableItem");
            this.ValidateTitleReference(this.TitleReplaceCarriableItem,     "Title_ReplaceCarriableItem");
            this.ValidateTitleReference(this.TitleReplaceSpecialSkill,      "Title_ReplaceSpecialSkill");
        }

        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            this.HideAll();
        }
    }
}