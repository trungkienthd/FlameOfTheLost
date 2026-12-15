namespace FlameOfTheLost
{
    public static class CharacterTargetValidationUtility
    {
        // --- Public APIs ---
        public static bool CanTarget(CharacterFaction selfFaction, CharacterFaction targetFaction)
        {
            if (selfFaction == targetFaction) return false;

            return selfFaction switch
            {
                CharacterFaction.Ally =>
                    targetFaction == CharacterFaction.Enemy ||
                    targetFaction == CharacterFaction.Neutral,

                CharacterFaction.Enemy =>
                    targetFaction == CharacterFaction.Player ||
                    targetFaction == CharacterFaction.Ally ||
                    targetFaction == CharacterFaction.Neutral,

                CharacterFaction.Neutral =>
                    targetFaction == CharacterFaction.Player ||
                    targetFaction == CharacterFaction.Enemy ||
                    targetFaction == CharacterFaction.Ally,

                CharacterFaction.Player =>
                    targetFaction == CharacterFaction.Enemy ||
                    targetFaction == CharacterFaction.Neutral,

                _ => false
            };
        }

        public static bool CanTarget(CharacterRootController attacker, CharacterRootController target)
        {
            if (attacker == null || target == null) return false;

            if (attacker == target) return false;

            return CanTarget(attacker.Faction, target.Faction);
        }
    }
}