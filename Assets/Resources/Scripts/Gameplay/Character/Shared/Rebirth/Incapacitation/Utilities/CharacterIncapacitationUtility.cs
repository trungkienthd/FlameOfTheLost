using System;
using System.Linq;
using UnityEngine;

namespace FlameOfTheLost
{
    public static class CharacterIncapacitationUtility
    {
        // --- Public APIs ---
        // 1. Suspend Character Systems
        public static void SuspendCharacterSystems(CharacterRootController character)
        {
            if (character == null) return;

            HPController hp = character.ResourcesController?.HP;
            if (hp == null) return;
            if (!hp.IsInRebirthProcess) return;

            CharacterIncapacitationContext context = new CharacterIncapacitationContext(character, hp.LifeState);

            var handlers = GetOrderedHandlers(character);

            foreach (var handler in handlers)
            {
                if (!hp.IsInRebirthProcess) break;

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

        // 2. Resume Character Systems
        public static void ResumeCharacterSystems(CharacterRootController character)
        {
            if (character == null) return;

            HPController hp = character.ResourcesController?.HP;
            if (hp == null) return;
            if (hp.IsIncapacitated) return;

            CharacterIncapacitationContext context = new CharacterIncapacitationContext(character, CharacterLifeState.Alive);

            var handlers = GetOrderedHandlers(character);

            // Resume in reverse priority order.
            for (int i = handlers.Length - 1; i >= 0; i--)
            {
                if (hp.IsIncapacitated) break;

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