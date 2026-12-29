using UnityEngine;

namespace FlameOfTheLost
{
    public struct HitboxActivationContext
    {
        // Null multiplier preserves identity for callers using a default context.
        public float? DamageMultiplier 
        {
            get; 
            set; 
        }
        public float DamageAdditive 
        {
            get;
            set; 
        }
        public float? KnockbackMultiplier
        {
            get; 
            set; 
        }
        public float KnockbackAdditive 
        { 
            get; 
            set; 
        }

        // Base values 
        public int DamageAmount
        {
            get; 
            set;
        }

        public float KnockbackForce
        {
            get; 
            set;
        }

        public Transform AttackOrigin
        {
            get; 
            set;
        }

        public CharacterFaction SourceFaction
        {
            get; 
            set;
        }

        public Vector2? KnockbackDirectionOverride
        {
            get;
            set;
        }
    }
}
