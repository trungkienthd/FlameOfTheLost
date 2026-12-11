namespace FlameOfTheLost
{
    public enum GateRejectType
    {
        None = 0,

        Silenced = 1,

        NotEnoughHP = 10,
        NotEnoughFP = 11,
        NotEnoughStamina = 12,

        ReserveWouldBreakMinStamina = 20,

        WouldSelfKill = 30,

        CharacterIsDead = 35,
        CharacterIsIncapacitated = 36,

        Unknown = 40,
    }
}