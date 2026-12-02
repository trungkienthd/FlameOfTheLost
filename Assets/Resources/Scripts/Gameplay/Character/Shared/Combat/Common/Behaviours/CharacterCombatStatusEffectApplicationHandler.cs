using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public class CharacterCombatStatusEffectApplicationHandler : CharacterBehaviourControllerBase
    {
        // --- References ---
        private StatusEffectController StatusEffectController => this.CharacterRootController.StatusEffectController;

        // --- Runtime ---
        //  1. Application-Limit Tracking
        //      1.1. Hitbox ID -> Receiver -> Applied Status Effects
        private readonly Dictionary<int, Dictionary<SkillStatusEffectReceiverType, HashSet<StatusEffectProfile>>> _firstHitAppliedMap = new();
        private IReadOnlyDictionary<int, Dictionary<SkillStatusEffectReceiverType, HashSet<StatusEffectProfile>>> FirstHitAppliedMap => _firstHitAppliedMap;

        //      1.2. Hitbox ID -> Receiver -> Target ID -> Status Effects
        private readonly Dictionary<int, Dictionary<SkillStatusEffectReceiverType, Dictionary<int, HashSet<StatusEffectProfile>>>> _oncePerTargetMap = new();
        private IReadOnlyDictionary<int, Dictionary<SkillStatusEffectReceiverType, Dictionary<int, HashSet<StatusEffectProfile>>>> OncePerTargetMap => _oncePerTargetMap;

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
            if (chance < 1f && Random.value > chance) return false;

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
            if (runtimeSkill == null) return;
            if (this.StatusEffectController == null) return;

            if (trigger != SkillStatusEffectTriggerType.OnAttackStart && trigger != SkillStatusEffectTriggerType.OnAttackEnd) return;

            foreach (var application in runtimeSkill.EnumerateStatusEffectApplications(trigger, SkillStatusEffectReceiverType.Self))
            {
                if (application == null || !application.IsValid) continue;

                float chance = Mathf.Clamp01(application.Chance);
                if (chance < 1f && Random.value > chance) continue;

                this.StatusEffectController.ApplyStatusEffect(application.StatusEffect, this.CharacterRootController.gameObject, application.Potency);
            }
        }

        //  3. Self Effects on Confirmed Hit
        public void ApplySkillStatusEffectsToSelfOnHitConfirmed(RuntimeSkill runtimeSkill, GameObject hitboxGameObject, int hitTargetID)
        {
            if (runtimeSkill == null) return;
            if (hitboxGameObject == null) return;
            if (this.StatusEffectController == null) return;

            int hitboxID = hitboxGameObject.GetInstanceID();

            this.ApplyToReceiverOnHitConfirmed
            (
                receiverStatusEffectController: this.StatusEffectController,
                receiverType: SkillStatusEffectReceiverType.Self,
                runtimeSkill: runtimeSkill,
                hitboxID: hitboxID,
                targetID: hitTargetID
            );
        }

        //  4. Target Effects on Confirmed Hit
        public void ApplySkillStatusEffectsToTargetOnHitConfirmed(RuntimeSkill runtimeSkill, CharacterRootController characterTarget, GameObject hitboxGameObject)
        {
            if (runtimeSkill == null) return;
            if (characterTarget == null) return;
            if (hitboxGameObject == null) return;

            // Apply to TARGET
            StatusEffectController targetStatusEffectController = characterTarget.StatusEffectController;
            if (targetStatusEffectController == null) return;

            int hitboxId = hitboxGameObject.GetInstanceID();
            int targetId = characterTarget.GetInstanceID();

            this.ApplyToReceiverOnHitConfirmed
            (
                receiverStatusEffectController: targetStatusEffectController,
                receiverType: SkillStatusEffectReceiverType.Target,
                runtimeSkill: runtimeSkill,
                hitboxID: hitboxId,
                targetID: targetId
            );
        }

        //  5. Tracking Cleanup
        public void ClearTrackingForHitbox(GameObject hitboxGameObject)
        {
            if (hitboxGameObject == null) return;

            int id = hitboxGameObject.GetInstanceID();

            _firstHitAppliedMap.Remove(id);
            _oncePerTargetMap.Remove(id);
        }
        public void ClearRuntimeTrackingAfterCharacterRefreshment()
        {
            _firstHitAppliedMap.Clear();
            _oncePerTargetMap.Clear();
        }

        // --- Helpers ---
        //  1. Apply to Receiver
        private void ApplyToReceiverOnHitConfirmed(StatusEffectController receiverStatusEffectController, SkillStatusEffectReceiverType receiverType, RuntimeSkill runtimeSkill, int hitboxID, int targetID)
        {
            if (receiverStatusEffectController == null) return;

            if (runtimeSkill == null) return;

            foreach (var application in runtimeSkill.EnumerateStatusEffectApplications(SkillStatusEffectTriggerType.OnHitConfirmed, receiverType))
            {
                if (application == null || !application.IsValid) continue;

                // a. Check application limits without registering.
                if (this.HasReachedApplicationLimit(application.Limit, receiverType, application.StatusEffect, hitboxID, targetID)) continue;

                // b. Roll application probability.
                float chance = Mathf.Clamp01(application.Chance);
                if (chance <= 0f) continue;
                if (chance < 1f && Random.value >= chance) continue;

                // c. Attempt actual Status Effect application.
                uint runtimeID = receiverStatusEffectController.ApplyStatusEffect(application.StatusEffect, this.CharacterRootController.gameObject, application.Potency);

                if (runtimeID == 0) continue;

                // d. Register only after successful application.
                this.RegisterSuccessfulApplication(application.Limit, receiverType, application.StatusEffect, hitboxID, targetID);
            }
        }

        //  2. Application Limits
        private bool HasReachedApplicationLimit(SkillStatusEffectApplicationLimitType limit, SkillStatusEffectReceiverType receiverType, StatusEffectProfile statusEffect, int hitboxID, int targetID)
        {
            if (statusEffect == null) return true;

            switch (limit)
            {
                case SkillStatusEffectApplicationLimitType.EveryValidHit:
                    return false;

                case SkillStatusEffectApplicationLimitType.FirstHitOnly:
                    {
                        if (!this.FirstHitAppliedMap.TryGetValue(hitboxID, out var receiverMap)) return false;

                        if (!receiverMap.TryGetValue(receiverType, out var appliedSet)) return false;

                        return appliedSet.Contains(statusEffect);
                    }

                case SkillStatusEffectApplicationLimitType.OncePerTargetPerAttack:
                    {
                        if (!this.OncePerTargetMap.TryGetValue(hitboxID, out var receiverMap)) return false;

                        if (!receiverMap.TryGetValue(receiverType, out var targetMap)) return false;
                        if (!targetMap.TryGetValue(targetID, out var appliedSet)) return false;

                        return appliedSet.Contains(statusEffect);
                    }

                default:
                    Debug.LogWarning($"[{this.gameObject.name}.{nameof(CharacterCombatStatusEffectApplicationHandler)}] Unhandled application limit: {limit}.", this);

                    // Unknown limits should not accidentally allow unlimited Status Effect applications.
                    return true;
            }
        }
        private void RegisterSuccessfulApplication(SkillStatusEffectApplicationLimitType limit, SkillStatusEffectReceiverType receiverType, StatusEffectProfile statusEffect, int hitboxID, int targetID)
        {
            switch (limit)
            {
                case SkillStatusEffectApplicationLimitType.EveryValidHit:
                    return;

                case SkillStatusEffectApplicationLimitType.FirstHitOnly:
                    this.TryRegisterFirstHitApplication(hitboxID, receiverType, statusEffect);
                    return;

                case SkillStatusEffectApplicationLimitType.OncePerTargetPerAttack:
                    this.TryRegisterOncePerTargetApplication(hitboxID, receiverType, targetID, statusEffect);
                    return;

                default:
                    return;
            }
        }

        //  3. First-Hit Registration
        private bool TryRegisterFirstHitApplication(int hitboxID, SkillStatusEffectReceiverType receiverType, StatusEffectProfile statusEffect)
        {
            if (!this.FirstHitAppliedMap.TryGetValue(hitboxID, out Dictionary<SkillStatusEffectReceiverType, HashSet<StatusEffectProfile>> receiverMap))
            {
                receiverMap = new Dictionary<SkillStatusEffectReceiverType, HashSet<StatusEffectProfile>>();
                _firstHitAppliedMap[hitboxID] = receiverMap;
            }

            if (!receiverMap.TryGetValue(receiverType, out HashSet<StatusEffectProfile> appliedSet))
            {
                appliedSet = new HashSet<StatusEffectProfile>();
                receiverMap[receiverType] = appliedSet;
            }

            return appliedSet.Add(statusEffect);
        }

        private bool TryRegisterOncePerTargetApplication(int hitboxID, SkillStatusEffectReceiverType receiverType, int targetID, StatusEffectProfile statusEffect)
        {
            if (!this.OncePerTargetMap.TryGetValue(hitboxID, out Dictionary<SkillStatusEffectReceiverType, Dictionary<int, HashSet<StatusEffectProfile>>> receiverMap))
            {
                receiverMap = new Dictionary<SkillStatusEffectReceiverType, Dictionary<int, HashSet<StatusEffectProfile>>>();
                _oncePerTargetMap[hitboxID] = receiverMap;
            }

            if (!receiverMap.TryGetValue(receiverType, out Dictionary<int, HashSet<StatusEffectProfile>> targetMap))
            {
                targetMap = new Dictionary<int, HashSet<StatusEffectProfile>>();
                receiverMap[receiverType] = targetMap;
            }

            if (!targetMap.TryGetValue(targetID, out HashSet<StatusEffectProfile> appliedSet))
            {
                appliedSet = new HashSet<StatusEffectProfile>();
                targetMap[targetID] = appliedSet;
            }

            return appliedSet.Add(statusEffect);
        }
    }
}
