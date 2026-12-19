namespace FlameOfTheLost
{
    public static class StatusEffectStatPeriodicUtility
    {
        public static bool ValidateMethod( StatusEffectStatPeriodicTarget target, StatusEffectStatPeriodicMethodType method)
        {
            switch (target)
            {
                case StatusEffectStatPeriodicTarget.HP:
                    return  method == StatusEffectStatPeriodicMethodType.Damage || 
                            method == StatusEffectStatPeriodicMethodType.Heal;

                case StatusEffectStatPeriodicTarget.FP:
                case StatusEffectStatPeriodicTarget.Stamina:
                    return  method == StatusEffectStatPeriodicMethodType.Drain || 
                            method == StatusEffectStatPeriodicMethodType.Restore;

                default:
                    return false;
            }
        }
    }
}