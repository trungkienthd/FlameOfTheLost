using UnityEngine;

namespace FlameOfTheLost
{
    public class ManualTargetPositionProvider : FOTLMonoBehaviour, ICombatTargetPositionProvider
    {
        // --- Data / Configs ---
        [SerializeField] private Vector2 _targetPosition;
        [SerializeField] private bool _hasTargetPosition;

        // -- Public APIs ---
        public void SetTargetPosition(Vector2 position)
        {
            _targetPosition = position;
            _hasTargetPosition = true;
        }

        public void ClearTargetPosition()
        {
            _hasTargetPosition = false;
        }

        public bool TryGetTargetPosition(Transform ownerTransform, out Vector2 targetPosition)
        {
            targetPosition = _targetPosition;

            return _hasTargetPosition;
        }
    }
}