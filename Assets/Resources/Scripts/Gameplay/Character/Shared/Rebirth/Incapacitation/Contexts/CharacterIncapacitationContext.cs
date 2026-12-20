namespace FlameOfTheLost
{
    public readonly struct CharacterIncapacitationContext
    {
        public CharacterRootController Character { get; }

        public CharacterLifeState LifeState { get; }

        public CharacterIncapacitationContext(CharacterRootController character, CharacterLifeState lifeState)
        {
            this.Character = character;
            this.LifeState = lifeState;
        }
    }
}