using UnityEngine;

namespace FlameOfTheLost
{
    public class KeyItemInteractableColliderHandler : KeyItemInteractableSubHandlerBase
    {
        // --- References ---
        //  1. Physical Colliders
        [Header("References - Physical Colliders")]
        [SerializeField] private Collider2D[] _physicalColliders = new Collider2D[0];
        private Collider2D[] PhysicalColliders => _physicalColliders;

        // --- Runtime ---
        //  1. Initialization
        private bool _isInitialized;

        //  2. Initial Collider States
        private bool[] _initialColliderEnabledStates;

        // --- Public APIs ---
        //  1. Initialize Collider State
        public bool TryInitializeColliderState()
        {
            if (!this.EnsureBound()) return false;
            if (this.Profile == null) return false;

            if (_isInitialized) return true;

            if (!this.IsColliderConfigurationValid()) return false;

            // a. Capture initial Collider states.
            int colliderCount = this.PhysicalColliders != null
                ? this.PhysicalColliders.Length
                : 0;

            _initialColliderEnabledStates = new bool[colliderCount];

            for (int i = 0; i < colliderCount; i++)
            {
                Collider2D physicalCollider = this.PhysicalColliders[i];

                if (physicalCollider == null) continue;

                _initialColliderEnabledStates[i] = physicalCollider.enabled;
            }

            // b. Mark initialization as completed.
            _isInitialized = true;

            return true;
        }

        //  2. Apply Collider State
        public void ApplyColliderState(bool isCompleted)
        {
            if (!this.EnsureBound()) return;
            if (!_isInitialized) return;
            if (this.Profile == null) return;

            if (!this.Profile.DisablePhysicalCollidersWhenCompleted) return;

            if (this.PhysicalColliders == null) return;

            for (int i = 0; i < this.PhysicalColliders.Length; i++)
            {
                Collider2D physicalCollider = this.PhysicalColliders[i];

                if (physicalCollider == null) continue;

                bool shouldBeEnabled = !isCompleted && _initialColliderEnabledStates[i];

                if (physicalCollider.enabled == shouldBeEnabled) continue;

                physicalCollider.enabled = shouldBeEnabled;
            }
        }

        // --- Helpers ---
        //  1. Configuration Validation
        private bool IsColliderConfigurationValid()
        {
            if (this.Profile == null) return false;

            if (!this.Profile.DisablePhysicalCollidersWhenCompleted) return true;

            if (this.PhysicalColliders == null || this.PhysicalColliders.Length == 0)
            {
                return this.ReportColliderConfigurationError("No Physical Colliders are assigned.");
            }

            Transform ownerTransform = this.KeyItemInteractableController.transform;

            for (int i = 0; i < this.PhysicalColliders.Length; i++)
            {
                Collider2D physicalCollider = this.PhysicalColliders[i];

                // a. Validate reference.
                if (physicalCollider == null) return this.ReportColliderConfigurationError($"Physical Collider [{i}] is not assigned.");

                // b. Validate Collider type.
                if (physicalCollider.isTrigger) return this.ReportColliderConfigurationError($"Physical Collider [{i}] is a Trigger.");

                // c. Validate ownership.
                Transform colliderTransform = physicalCollider.transform;
                if (colliderTransform != ownerTransform && !colliderTransform.IsChildOf(ownerTransform))
                {
                    return this.ReportColliderConfigurationError($"Physical Collider [{i}] does not belong to this KeyItemInteractable.");
                }
            }

            return true;
        }

        private bool ReportColliderConfigurationError(string message)
        {
            Debug.LogError($"[{this.gameObject.name}.{this.GetType().Name}] {message}", this);
            return false;
        }

        // --- FOTLSubBehaviour Overrides ---
        protected override void OnUnbinding(KeyItemInteractableController brainBehaviour)
        {
            _isInitialized = false;
            _initialColliderEnabledStates = null;

            base.OnUnbinding(brainBehaviour);
        }
    }
}