using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FlameOfTheLost
{
    public static class CharacterRefreshUtility
    {
        // --- Runtime ---
        private static readonly HashSet<CharacterRootController> RefreshingCharacters = new();

        // --- Public APIs ---
        // 1. Placement Refresh
        public static void RefreshCharacter(CharacterRootController character, Vector3 position, Quaternion rotation, CharacterFacingStatus facing, CharacterRefreshOrigin refreshOrigin)
        {
            if (character == null) return;

            if (character.ResourcesController?.HP?.IsRebirthRefreshInProgress == true) return;

            CharacterRefreshTarget target = new CharacterRefreshTarget(position, rotation, facing);

            CharacterRefreshContext context = new CharacterRefreshContext(character, target, refreshOrigin);

            CharacterRefreshUtility.ExecuteRefresh(context, applyTransform: true);
        }

        // 2. In-Place Character Refresh
        internal static bool RefreshCharacterInPlace(CharacterRootController character, CharacterRefreshOrigin refreshOrigin)
        {
            if (character == null) return false;

            if (refreshOrigin == CharacterRefreshOrigin.Rebirth)
            {
                if (character.ResourcesController?.HP?.IsRebirthRefreshInProgress != true) return false;
            }

            Rigidbody2D rb = character.Rigidbody2D;

            Vector3 position = character.transform.position;
            Quaternion rotation = character.transform.rotation;

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }

            CharacterFacingStatus facing = character.VisualController != null
                ? character.VisualController.FacingStatus
                : CharacterFacingStatus.Down;

            CharacterRefreshTarget target = new CharacterRefreshTarget(position, rotation, facing);

            CharacterRefreshContext context = new CharacterRefreshContext(character, target, refreshOrigin);

            return CharacterRefreshUtility.ExecuteRefresh(context, applyTransform: false);
        }

        // --- Helpers ---
        // 1. Refresh Transaction
        private static bool ExecuteRefresh(CharacterRefreshContext context, bool applyTransform)
        {
            CharacterRootController character = context.Character;

            if (character == null) return false;

            if (!RefreshingCharacters.Add(character)) return false;

            try
            {
                if (applyTransform)
                {
                    CharacterRefreshUtility.ApplyTransform(context);
                }

                CharacterRefreshUtility.RefreshCharacterSystems(context);

                return character != null;
            }
            finally
            {
                RefreshingCharacters.Remove(character);
            }
        }

        //  2. Transform Placement
        private static void ApplyTransform(CharacterRefreshContext context)
        {
            Rigidbody2D rb = context.Character.GetComponent<Rigidbody2D>();

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;

                rb.position = context.RefreshTarget.Position;

                rb.rotation = context.RefreshTarget.Rotation.eulerAngles.z;
            }
            else
            {
                context.Character.transform.SetPositionAndRotation(context.RefreshTarget.Position, context.RefreshTarget.Rotation);
            }
        }

        // 3. Character System Refresh
        private static void RefreshCharacterSystems(CharacterRefreshContext context)
        {
            ICharacterRefreshable[] refreshableSystems = context.Character
                .GetComponentsInChildren<MonoBehaviour>(true)
                .OfType<ICharacterRefreshable>()
                .OrderBy(system => system.RefreshmentConfigurePriority)
                .ToArray();

            foreach (ICharacterRefreshable system in refreshableSystems)
            {
                if (context.Character == null) break;

                if (system is UnityEngine.Object obj && obj == null) continue;

                system.RefreshCharacter(context);
            }
        }
    }
}