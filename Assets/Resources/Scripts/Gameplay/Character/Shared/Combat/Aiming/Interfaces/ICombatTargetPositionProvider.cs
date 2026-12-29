using UnityEngine;

namespace FlameOfTheLost
{
    public interface ICombatTargetPositionProvider
    {
        public bool TryGetTargetPosition(Transform ownerTransform, out Vector2 targetPosition);
    }
}