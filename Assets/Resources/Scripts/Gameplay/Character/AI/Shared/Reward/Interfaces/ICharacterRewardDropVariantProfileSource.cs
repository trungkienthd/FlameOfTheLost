namespace FlameOfTheLost
{
    public interface ICharacterRewardDropVariantProfileSource
    {
        public CharacterRewardDropProfile RewardDropProfile { get; }

        public CharacterRewardDropProfile ResolvedRewardDropProfile { get; }
    }
}