using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlameOfTheLost
{
    public class NPCQuestRewardHandler : NPCBehaviourControllerBase
    {
        // --- References ---
        [Header("References - Reward Grant Service")]
        [SerializeField] private MonoBehaviour _rewardGrantServiceBehaviour;
        private INPCQuestRewardGrantService RewardGrantService => _rewardGrantServiceBehaviour as INPCQuestRewardGrantService;

        // --- Events ---
        public event Action<PlayerRootController, NPCQuestRewardEntry> RewardGranted;

        // --- Public APIs ---
        public bool TryGrantRewards(PlayerRootController player, NPCQuestRewardProfile questReward)
        {
            if (player == null) return false;

            if (questReward == null) return true;

            GameConditionController conditions = this.GetGameConditionController();
            if (conditions == null) return false;

            if (!this.AreRewardEntriesValid(questReward)) return false;

            IReadOnlyList<NPCQuestRewardEntry> entries = questReward.Entries;
            if (entries == null || entries.Count == 0) return true;

            // a. Validate all unclaimed entries first.
            foreach (NPCQuestRewardEntry entry in entries)
            {
                if (conditions.GetConditionState(entry.ClaimedCondition)) continue;

                if (this.RewardGrantService == null)
                {
                    Debug.LogError($"[{this.gameObject.name}.{nameof(NPCQuestRewardHandler)}] Reward grant service is missing.", this);
                    return false;
                }

                if (this.RewardGrantService is NPCQuestRewardGrantServiceProvider concreteService)
                {
                    if (!concreteService.CanGrantReward(player, entry)) return false;
                }
            }

            // b. Deliver rewards one entry at a time.
            foreach (NPCQuestRewardEntry entry in entries)
            {
                if (conditions.GetConditionState(entry.ClaimedCondition)) continue;

                if (!this.RewardGrantService.TryGrantReward(player, entry)) return false;

                conditions.SatisfyCondition(entry.ClaimedCondition);                    // Only mark an entry claimed after delivery.

                this.RewardGranted?.Invoke(player, entry);
            }

            return true;
        }

        // --- Helpers ---
        //  1. Reward Profile Validation
        private bool AreRewardEntriesValid(NPCQuestRewardProfile questReward)
        {
            if (questReward == null) return true;
            if (questReward.Entries == null) return true;

            HashSet<GameConditionKey> claimedKeys = new();

            foreach (NPCQuestRewardEntry entry in questReward.Entries)
            {
                if (entry == null) return false;
                if (entry.Amount <= 0) return false;

                if (entry.ClaimedCondition == GameConditionKey.None)
                {
                    Debug.LogError($"[{this.CharacterName}.{nameof(NPCQuestRewardHandler)}] Reward claimed condition cannot be None.", this);
                    return false;
                }

                if (!claimedKeys.Add(entry.ClaimedCondition))
                {
                    Debug.LogError($"[{this.CharacterName}.{nameof(NPCQuestRewardHandler)}] Duplicate claimed condition: {entry.ClaimedCondition}.", this);
                    return false;
                }

                if (entry.RewardType == NPCQuestRewardType.Item && entry.Item == null)
                {
                    Debug.LogError($"[{this.CharacterName}{nameof(NPCQuestRewardHandler)}] Item reward has no ItemProfile.", this);
                    return false;
                }

                if (entry.RewardType != NPCQuestRewardType.Item && entry.RewardType != NPCQuestRewardType.LostEmbers) return false;
            }

            return true;
        }

        //  2. Game Conditions
        private GameConditionController GetGameConditionController()
        {
            return UnityEngine.Object.FindFirstObjectByType<GameConditionController>(FindObjectsInactive.Include);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (_rewardGrantServiceBehaviour != null && this.RewardGrantService == null)
            {
                Debug.LogError($"[{this.CharacterName}.{nameof(NPCQuestRewardHandler)}] Assigned reward service does not implement {nameof(INPCQuestRewardGrantService)}.", this);
            }
        }
    }
}
