namespace FlameOfTheLost
{
    // One execution, not one skill profile or one projectile.
    public sealed class RuntimeCombatAttack
    {
        public RuntimeSkill Skill { get; }
        public AttackSide Side { get; }
        public uint Generation { get; }
        public ProjectileProfile Projectile { get; internal set; }
        internal ProjectileCostRecord ProjectileCost { get; set; }
        internal int ReservationID { get; set; } = -1;
        internal int PendingHitboxes { get; set; }
        internal bool HasConfirmedHit { get; set; }
        internal bool WindowStarted { get; set; }
        internal bool ExecutionFinished { get; set; }
        internal bool ReleasedProjectile { get; set; }
        internal bool Retired { get; set; }

        internal RuntimeCombatAttack(RuntimeSkill skill, AttackSide side, uint generation)
        {
            this.Skill = skill;
            this.Side = side;
            this.Generation = generation;
        }
    }
}
