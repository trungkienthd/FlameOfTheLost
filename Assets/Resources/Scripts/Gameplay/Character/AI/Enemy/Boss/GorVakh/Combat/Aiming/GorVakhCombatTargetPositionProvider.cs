using UnityEngine;

namespace FlameOfTheLost
{
    public sealed class GorVakhCombatTargetPositionProvider : CharacterBehaviourBase,
        ICombatTargetPositionProvider,
        ICombatAimingProvider
    {
        private GorVakhBrainController GorVakhBrain => (this.CharacterRootController as BossRootController)?.BossBrainController as GorVakhBrainController;

        // --- Public APIs ---
        //  1. Target Position Provider
        public bool TryGetTargetPosition(Transform ownerTransform, out Vector2 targetPosition)
        {
            targetPosition = Vector2.zero;

            GorVakhBrainController brain = this.GorVakhBrain;
            if (brain == null) return false;
            if (brain.IsBrainActivityBlocked) return false;
            if (!brain.HasValidEngagedTarget()) return false;

            targetPosition = brain.EngagedTarget.transform.position;

            return true;
        }

        //  2. Aiming Provider
        public bool TryGetAimDirection(Transform ownerTransform, out Vector2 aimDirection)
        {
            aimDirection = Vector2.zero;

            if (ownerTransform == null) return false;

            if (!this.TryGetTargetPosition(ownerTransform, out Vector2 targetPosition)) return false;

            Vector2 direction = targetPosition - (Vector2)ownerTransform.position;
            if (direction.sqrMagnitude <= 0.0001f) return false;

            aimDirection = direction.normalized;

            return true;
        }
    }
}