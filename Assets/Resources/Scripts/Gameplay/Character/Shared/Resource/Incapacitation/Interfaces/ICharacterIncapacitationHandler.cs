namespace FlameOfTheLost
{
    public interface ICharacterIncapacitationHandler
    {
        public int IncapacitationPriority { get; }

        public void SuspendForIncapacitation(CharacterIncapacitationContext context);

        public void ResumeAfterIncapacitation(CharacterIncapacitationContext context);
    }
}