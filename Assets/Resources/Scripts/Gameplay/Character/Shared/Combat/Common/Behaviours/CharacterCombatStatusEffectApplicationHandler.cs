using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FlameOfTheLost
{
    public class CharacterCombatStatusEffectApplicationHandler : CharacterCombatSubBehaviourBase
    {
        // --- References ---
        private StatusEffectController StatusEffectController => this.CharacterRootController?.StatusEffectController;

        // --- Public APIs ---
        //  1. Generic apply-to-self
        public bool TryApplyStatusEffectApplicationToSelf(StatusEffectApplicationEntry application)
        {
            return this.TryApplyStatusEffectApplicationToSelf(application, this.gameObject);
        }
        public bool TryApplyStatusEffectApplicationToSelf(StatusEffectApplicationEntry application, GameObject sourceOverride)
        {
            if (application == null) return false;
            if (!application.IsValid) return false;
            if (this.StatusEffectController == null) return false;

            GameObject source = sourceOverride != null ? sourceOverride : this.gameObject;

            float chance = Mathf.Clamp01(application.Chance);
            if (chance <= 0f || (chance < 1f && Random.value >= chance)) return false;

            uint runtimeId = this.StatusEffectController.ApplyStatusEffect(application.StatusEffect, source, application.Potency);

            return runtimeId != 0;
        }
        public int TryApplyStatusEffectApplicationsToSelf(IEnumerable<StatusEffectApplicationEntry> applications)
        {
            return this.TryApplyStatusEffectApplicationsToSelf(applications, this.gameObject);
        }
        public int TryApplyStatusEffectApplicationsToSelf(IEnumerable<StatusEffectApplicationEntry> applications, GameObject sourceOverride)
        {
            if (applications == null) return 0;
            if (this.StatusEffectController == null) return 0;

            int appliedCount = 0;

            foreach (StatusEffectApplicationEntry application in applications)
            {
                if (this.TryApplyStatusEffectApplicationToSelf(application, sourceOverride))
                {
                    appliedCount++;
                }
            }

            return appliedCount;
        }

        //  2. Self Effects on Attack Start / End
        public void ApplySkillStatusEffectsToSelf(RuntimeSkill runtimeSkill, SkillStatusEffectTriggerType trigger)
        {
            if (!this.EnsureBound()) return;

            if (this.CombatController.IsCombatIncapacitated) return;

            if (runtimeSkill == null) return;

            if (this.StatusEffectController == null) return;

            if (trigger != SkillStatusEffectTriggerType.OnAttackStart && trigger != SkillStatusEffectTriggerType.OnAttackEnd) return;

            foreach (var application in runtimeSkill.EnumerateStatusEffectApplications(trigger, SkillStatusEffectReceiverType.Self))
            {
                // Previous applications may have synchronously interrupted combat or changed Life State.
                if (this.CombatController.IsCombatIncapacitated) return;

                if (application == null || !application.IsValid) continue;

                float chance = Mathf.Clamp01(application.Chance);
                if (chance <= 0f || (chance < 1f && Random.value >= chance)) continue;

                this.StatusEffectController.ApplyStatusEffect(application.StatusEffect, this.CharacterRootController.gameObject, application.Potency);
            }
        }

        // Limits are scoped to the entire attack execution, not the collider instance.
        private readonly Dictionary<RuntimeCombatAttack, HashSet<(SkillStatusEffectReceiverType, StatusEffectProfile, int)>> _attackApplications = new();

        internal void ApplyAttackEffectsOnHit(RuntimeCombatAttack attack, int targetID, CharacterRootController target, bool toSelf)
        {
            if (!this.IsBound || attack == null) return;

            var receiver = toSelf ? SkillStatusEffectReceiverType.Self : SkillStatusEffectReceiverType.Target;

            var controller = toSelf ? this.StatusEffectController : target?.StatusEffectController;
            if (controller == null) return;

            foreach (var application in attack.Skill.EnumerateStatusEffectApplications(SkillStatusEffectTriggerType.OnHitConfirmed, receiver))
            {
                if (application == null || !application.IsValid || !this.CombatController.IsCurrent(attack)) continue;

                var limit = application.Limit;
                bool limited = limit != SkillStatusEffectApplicationLimitType.EveryValidHit;
                if (limited && limit != SkillStatusEffectApplicationLimitType.FirstHitOnly && limit != SkillStatusEffectApplicationLimitType.OncePerTargetPerAttack) continue;

                var key = (receiver, application.StatusEffect, limit == SkillStatusEffectApplicationLimitType.FirstHitOnly ? 0 : targetID);
                if (limited && _attackApplications.TryGetValue(attack, out var existing) && existing.Contains(key)) continue;

                float chance = Mathf.Clamp01(application.Chance);
                if (chance <= 0f || (chance < 1f && Random.value >= chance)) continue;

                uint runtimeID = controller.ApplyStatusEffect(application.StatusEffect, this.CharacterRootController.gameObject, application.Potency);
                if (runtimeID == 0 || !limited || !this.CombatController.IsCurrent(attack)) continue;

                if (!_attackApplications.TryGetValue(attack, out var applied))
                {
                    applied = new HashSet<(SkillStatusEffectReceiverType, StatusEffectProfile, int)>();
                    _attackApplications.Add(attack, applied);
                }

                applied.Add(key);
            }
        }

        internal void ClearAttackTracking(RuntimeCombatAttack attack) => _attackApplications.Remove(attack);

        public void ClearRuntimeTrackingAfterCharacterRefreshment() => _attackApplications.Clear();

        protected override void OnUnbound(CharacterCombatController brainBehaviour)
        {
            _attackApplications.Clear();
            base.OnUnbound(brainBehaviour);
        }
    }
}