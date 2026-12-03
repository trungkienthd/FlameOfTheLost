namespace FlameOfTheLost
{
    public static class CharacterRewardDistributionUtility
    {
        // --- Public APIs ---
        //  1. Defeated Character Reward Distribution
        public static bool TryDistributeRewardFromDefeatedCharacter(CharacterRootController receiverCharacter, CharacterRootController defeatedCharacter)
        {
            if (receiverCharacter == null) return false;
            if (defeatedCharacter == null) return false;

            if (receiverCharacter == defeatedCharacter) return false;

            // Allies never provide defeat rewards.
            if (defeatedCharacter.Faction == CharacterFaction.Ally) return false;

            bool isAICharacter = defeatedCharacter is CharacterAIRootController;
            bool isNPC = defeatedCharacter is NPCRootController;

            // Only AI Characters and NPCs with an
            // appropriate provider can grant defeat rewards.
            if (!isAICharacter && !isNPC) return false;

            if (isNPC)
            {
                // NPC rewards are credited only to the Player.
                if (receiverCharacter is not PlayerRootController) return false;

                // Non-combat NPCs cannot provide defeat rewards.
                if (defeatedCharacter.Faction != CharacterFaction.Enemy && defeatedCharacter.Faction != CharacterFaction.Neutral) return false;

                // Sir Aldric must actually have been betrayed.
                if (defeatedCharacter.Id == 14201)
                {
                    GameConditionController conditions = GameConditionController.Instance;
                    if (conditions == null || !conditions.GetConditionState(GameConditionKey.SirAldricBetrayed)) return false;
                }
            }

            if (defeatedCharacter is not ICharacterRewardDropProviderSource source) return false;

            CharacterRewardDropProvider dropProvider = source.RewardDropProvider;
            if (dropProvider == null) return false;

            bool distributedAnything = false;

            // a. Lost Embers
            CharacterRewardWalletController wallet = receiverCharacter.RewardWalletController;
            if (wallet != null && CharacterRewardDistributionUtility.TryDistributeReward(dropProvider, wallet))
            {
                distributedAnything = true;
            }

            // b. Item Drops
            if (dropProvider.TryDropItems())
            {
                distributedAnything = true;
            }

            // c. Reward VFX
            if (distributedAnything)
            {
                receiverCharacter.RewardVFXHandler?.PlayGainVFX();
                defeatedCharacter.RewardVFXHandler?.PlayReleaseVFX();
            }

            return distributedAnything;
        }

        //  2. Lost Embers Distribution
        public static bool TryDistributeReward(CharacterRewardDropProvider dropProvider, CharacterRewardWalletController walletController)
        {
            if (dropProvider == null) return false;
            if (walletController == null) return false;

            int amount = dropProvider.RewardAmount;
            if (amount <= 0) return false;
            if (amount > int.MaxValue - walletController.CurrentAmount) return false;       // Prevent wallet integer overflow.

            walletController.Add(amount);

            return true;
        }
    }
}
