using System;
using System.Linq;
using UnityEngine;

namespace FlameOfTheLost
{
    public static class CharacterIncapacitationUtility
    {
        // --- Public APIs ---
        // 1. Suspend character systems.
        public static void SuspendCharacterSystems(CharacterRootController character)
        {
            if (character == null) return;
            if (character.ResourcesController.HP == null) return;
            if (!character.ResourcesController.HP.IsRebirthing) return;

            CharacterIncapacitationContext context = new CharacterIncapacitationContext(character, character.ResourcesController.HP.LifeState);

            var handlers = GetOrderedHandlers(character);

            foreach (var handler in handlers)
            {
                if (!character.ResourcesController.HP.IsRebirthing) break;

                if (handler is UnityEngine.Object obj && obj == null) continue;

                try
                {
                    handler.SuspendForIncapacitation(context);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, character);
                }
            }
        }

        // 2. Resume character systems.
        public static void ResumeCharacterSystems(CharacterRootController character)
        {
            if (character == null) return;
            if (character.ResourcesController.HP == null) return;
            if (!character.ResourcesController.HP.IsAlive) return;

            CharacterIncapacitationContext context = new CharacterIncapacitationContext(character, CharacterLifeState.Alive);

            var handlers = GetOrderedHandlers(character);

            // Resume in reverse order.
            for (int i = handlers.Length - 1; i >= 0; i--)
            {
                if (!character.ResourcesController.HP.IsAlive) break;

                var handler = handlers[i];
                if (handler is UnityEngine.Object obj && obj == null) continue;

                try
                {
                    handler.ResumeAfterIncapacitation(context);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, character);
                }
            }
        }

        // --- Helpers ---
        private static ICharacterIncapacitationHandler[] GetOrderedHandlers(CharacterRootController character)
        {
            return character
                .GetComponentsInChildren<MonoBehaviour>(true)
                .OfType<ICharacterIncapacitationHandler>()
                .OrderBy(handler => handler.IncapacitationPriority)
                .ToArray();
        }
    }
}