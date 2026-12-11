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
            if (character.HPController == null) return;
            if (!character.HPController.IsRebirthing) return;

            CharacterIncapacitationContext context = new CharacterIncapacitationContext(character, character.HPController.LifeState);

            var handlers = GetOrderedHandlers(character);

            foreach (var handler in handlers)
            {
                if (!character.HPController.IsRebirthing) break;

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
            if (character.HPController == null) return;
            if (!character.HPController.IsAlive) return;

            CharacterIncapacitationContext context = new CharacterIncapacitationContext(character, CharacterLifeState.Alive);

            var handlers = GetOrderedHandlers(character);

            // Resume in reverse order.
            for (int i = handlers.Length - 1; i >= 0; i--)
            {
                if (!character.HPController.IsAlive) break;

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