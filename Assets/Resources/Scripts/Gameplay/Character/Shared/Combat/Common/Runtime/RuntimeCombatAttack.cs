using UnityEngine;

namespace FlameOfTheLost
{
    public sealed class RuntimeCombatAttack
    {
        // --- Common ---
        public RuntimeSkill Skill { get; }
        public AttackSide Side { get; }
        public uint Generation { get; }

        // --- Targeting ---
        public Vector2? TargetPosition { get; internal set; }

        // --- Projectile-specific ---
        public ProjectileProfile Projectile { get; internal set; }

        internal ProjectileCostRecord ProjectileCost { get; set; }

        // --- Resource reservation ---
        internal int ReservationID { get; set; } = -1;

        // --- Runtime lifecycle ---
        internal int PendingHitboxes { get; set; }

        internal bool HasConfirmedHit { get; set; }

        internal bool WindowStarted { get; set; }

        internal bool ExecutionFinished { get; set; }

        internal bool HasCommittedDelivery { get; set; }

        internal bool Retired { get; set; }

        // --- Derived states ---
        internal bool ReleasedProjectile => this.Skill.Style == SkillStyle.Ranged && this.HasCommittedDelivery;

        internal bool UsesIndependentHitboxDelivery => this.Skill.Style == SkillStyle.Ranged || this.Skill.Style == SkillStyle.Area;

        internal RuntimeCombatAttack(RuntimeSkill skill, AttackSide side, uint generation)
        {
            this.Skill = skill;
            this.Side = side;
            this.Generation = generation;
        }
    }
}