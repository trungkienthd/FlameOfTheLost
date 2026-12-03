namespace FlameOfTheLost
{
    public interface INPCQuestRewardGrantService
    {
        public bool TryGrantReward(PlayerRootController player, NPCQuestRewardEntry reward);
    }
}
