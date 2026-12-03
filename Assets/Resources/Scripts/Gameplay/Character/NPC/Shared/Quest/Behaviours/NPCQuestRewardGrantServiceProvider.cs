namespace FlameOfTheLost
{
    public class NPCQuestRewardGrantServiceProvider : FOTLMonoBehaviour, INPCQuestRewardGrantService
    {
        // --- Public APIs ---
        //  1. Reward Validation
        public bool CanGrantReward(PlayerRootController player, NPCQuestRewardEntry reward)
        {
            if (player == null || reward == null) return false;

            if (reward.Amount <= 0) return false;

            switch (reward.RewardType)
            {
                case NPCQuestRewardType.LostEmbers:
                    {
                        CharacterRewardWalletController wallet = player.RewardWalletController;
                        if (wallet == null) return false;

                        // Avoid integer overflow.
                        return reward.Amount <= int.MaxValue - wallet.CurrentAmount;
                    }

                case NPCQuestRewardType.Item:
                    {
                        if (reward.Item == null) return false;

                        InventoryController inventory = player.InventoryController;
                        if (inventory == null) return false;

                        return inventory.CanAddItem(reward.Item, reward.Amount);
                    }

                default:
                    return false;
            }
        }

        //  2. INPCRewardGrantService Implementation
        public bool TryGrantReward(PlayerRootController player, NPCQuestRewardEntry reward)
        {
            if (!this.CanGrantReward(player, reward)) return false;

            switch (reward.RewardType)
            {
                case NPCQuestRewardType.LostEmbers:
                    return this.TryGrantLostEmbers(player, reward.Amount);

                case NPCQuestRewardType.Item:
                    return this.TryGrantItem(player, reward.Item, reward.Amount);

                default:
                    return false;
            }
        }

        // --- Helpers ---
        //  1. Lost Embers
        private bool TryGrantLostEmbers(PlayerRootController player, int amount)
        {
            CharacterRewardWalletController wallet = player.RewardWalletController;
            if (wallet == null) return false;

            if (amount <= 0) return false;
            if (amount > int.MaxValue - wallet.CurrentAmount) return false;

            wallet.Add(amount);

            return true;
        }

        //  2. Items
        private bool TryGrantItem(PlayerRootController player, ItemProfile item, int amount)
        {
            InventoryController inventory = player.InventoryController;

            if (inventory == null) return false;
            if (item == null || amount <= 0) return false;

            if (!inventory.CanAddItem(item, amount)) return false;

            return inventory.TryAddItem(item, amount);
        }
    }
}
