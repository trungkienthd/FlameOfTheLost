using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    [RequireComponent(typeof(Collider2D))]
    public class CharacterAITargetDetectionTriggerController : CharacterBehaviourControllerBase
    {
        // --- References ---
        [Header("References - AI Detection")]
        [SerializeField]
        private CharacterAITargetDetectionHandler _targetDetectionHandler;
        internal CharacterAITargetDetectionHandler TargetDetectionHandler => _targetDetectionHandler;

        [Header("References - Collider (Trigger)")]
        [SerializeField] private Collider2D _triggerCollider;
        private Collider2D TriggerCollider => _triggerCollider;

        // --- Configs ---
        [Header("Detection")]
        [SerializeField] private CharacterAITargetDetectionRangeType _rangeType;
        private CharacterAITargetDetectionRangeType RangeType => _rangeType;

        // --- Runtime ---
        private readonly List<Collider2D> _overlappingColliders = new();

        // --- Unity Callbacks ---
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (this.TargetDetectionHandler == null) return;
            if (!this.TryGetTarget(other, out CharacterRootController target)) return;

            this.LogDebug($"Target entered detection trigger. Target: {this.GetObjectName(target)}, Range Type: {this.RangeType}.");

            this.TargetDetectionHandler.RegisterTarget(target, this.RangeType);
        }   
        private void OnTriggerExit2D(Collider2D other)
        {
            if (this.TargetDetectionHandler == null) return;
            if (!this.TryGetTarget(other, out CharacterRootController target)) return;

            this.LogDebug($"Target left detection trigger. Target: {this.GetObjectName(target)}, Range Type: {this.RangeType}.");

            this.TargetDetectionHandler.UnregisterTarget(target, this.RangeType);
        }

        // --- Public APIs ---
        public void CollectOverlappingTargets(CharacterAITargetDetectionHandler handler)
        {
            if (handler == null || this.TriggerCollider == null || !this.TriggerCollider.enabled) return;

            _overlappingColliders.Clear();

            ContactFilter2D filter = ContactFilter2D.noFilter;

            filter.useTriggers = true;

            this.TriggerCollider.Overlap(filter, _overlappingColliders);

            foreach (Collider2D other in _overlappingColliders)
            {
                if (!this.TryGetTarget(other, out CharacterRootController target)) continue;

                handler.RegisterTarget(target, this.RangeType);
            }
        }


        // --- Helpers ---
        private bool TryGetTarget(Collider2D other, out CharacterRootController target)
        {
            target = null;

            if (other == null) return false;

            target = other.GetComponentInParent<CharacterRootController>();
            if (target == null) return false;
            Collider2D identity = target.DetectionIdentityCollider != null
                ? target.DetectionIdentityCollider
                : target.MainCollider2D;

            return other == identity;
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.TargetDetectionHandler == null) _targetDetectionHandler = this.GetComponentInParent<CharacterAITargetDetectionHandler>(true);

            if (this.TriggerCollider == null) _triggerCollider = this.GetComponent<Collider2D>();
            if (this.TriggerCollider != null) this.TriggerCollider.isTrigger = true;
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.TargetDetectionHandler == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(CharacterAITargetDetectionTriggerController)}] {nameof(CharacterAITargetDetectionHandler)} is missing.", this);
            }

            if (this.TriggerCollider == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(CharacterAITargetDetectionTriggerController)}] Trigger Collider is missing.", this);
            }
        }
    }
}
