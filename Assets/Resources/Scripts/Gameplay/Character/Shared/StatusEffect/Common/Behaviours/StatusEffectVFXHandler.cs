using UnityEngine;

namespace FlameOfTheLost
{
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(Animator))]
    public class StatusEffectVFXHandler : FOTLMonoBehaviour
    {
        // --- References ---
        [Header("References")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Animator _animator;
        private SpriteRenderer SpriteRenderer
        {
            get => _spriteRenderer;
            set => _spriteRenderer = value;
        }
        private Animator Animator
        {
            get => _animator;
            set => _animator = value;
        }

        // --- Configuration ---
        [Header("Configuration")]
        [SerializeField] private AnimationClip _placeholderClip;
        private AnimationClip PlaceholderClip => _placeholderClip;

        // --- Runtime ---
        [Header("Runtime")]
        [SerializeField] private uint _runtimeStatusEffectID;
        [SerializeField] private StatusEffectProfile _statusEffectProfile;
        [SerializeField] private GameObject _ownerRoot;
        public uint RuntimeStatusEffectID => _runtimeStatusEffectID;
        public StatusEffectProfile StatusEffectProfile => _statusEffectProfile;

        public GameObject OwnerRoot => _ownerRoot;

        private RuntimeAnimatorController _baseController;

        private AnimatorOverrideController _runtimeOverrideController;
        public AnimatorOverrideController RuntimeOverrideController
        {
            get => _runtimeOverrideController;
            private set => _runtimeOverrideController = value;
        }

        // --- Public APIs ---
        public void Initialize(uint runtimeStatusEffectID, StatusEffectProfile profile, GameObject ownerRoot, int ownerVisualSortingOrder)
        {
            // Support initialization of dynamically instantiated objects.
            if (this.SpriteRenderer == null || this.Animator == null || _baseController == null)
            {
                this.CacheInternalReferences();
            }

            _runtimeStatusEffectID = runtimeStatusEffectID;

            _statusEffectProfile = profile;

            _ownerRoot = ownerRoot;

            this.ApplyOwnerLayer();
            this.ApplySortingOrder(ownerVisualSortingOrder);
            this.ApplyAnimationClip();
        }

        // --- Helpers ---
        // 1. Owner Layer
        private void ApplyOwnerLayer()
        {
            if (this.OwnerRoot == null) return;

            this.gameObject.layer = this.OwnerRoot.layer;
        }

        // 2. Sorting Order
        private void ApplySortingOrder(int ownerVisualSortingOrder)
        {
            if (this.SpriteRenderer == null) return;

            int offset = 5;

            if (this.StatusEffectProfile != null)
            {
                offset = this.StatusEffectProfile.VFXSortingOrderOffset;
            }

            this.SpriteRenderer.sortingOrder = ownerVisualSortingOrder + offset;
        }

        // 3. Animation
        private void ApplyAnimationClip()
        {
            this.ReleaseOverride();

            if (this.Animator == null || this.StatusEffectProfile == null || this.StatusEffectProfile.VFXClip == null || this.PlaceholderClip == null || _baseController == null) return;

            this.RuntimeOverrideController = new AnimatorOverrideController(_baseController);
            this.RuntimeOverrideController[this.PlaceholderClip] = this.StatusEffectProfile.VFXClip;
            this.Animator.runtimeAnimatorController = this.RuntimeOverrideController;
        }
        private void ReleaseOverride()
        {
            if (this.RuntimeOverrideController == null) return;

            if (this.Animator != null && this.Animator.runtimeAnimatorController == this.RuntimeOverrideController)
            {
                this.Animator.runtimeAnimatorController = _baseController;
            }

            UnityEngine.Object.Destroy(this.RuntimeOverrideController);

            this.RuntimeOverrideController = null;
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.SpriteRenderer == null) this.SpriteRenderer = this.GetComponent<SpriteRenderer>();

            if (this.Animator == null) this.Animator = this.GetComponent<Animator>();

            if (this.Animator != null && _baseController == null)
            {
                _baseController = this.Animator.runtimeAnimatorController;
            }
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.SpriteRenderer == null || this.Animator == null || this.PlaceholderClip == null || _baseController == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(StatusEffectVFXHandler)}] Incomplete Status Effect VFX prefab references.", this);
            }
        }
        protected override void CleanupStates()
        {
            this.ReleaseOverride();

            base.CleanupStates();
        }
    }
}