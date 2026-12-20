using System;
using UnityEngine;

namespace FlameOfTheLost
{
    public class NPCRootController : CharacterRootController<NPCProfile>, ICharacterRewardDropProviderSource
    {
        // --- References ---
        //  1. NPC Brain
        [Header("References (NPCRootController) - Brain")]
        [SerializeField] private NPCBrainController _npcBrainController;
        [SerializeField] private NPCAttackReactionHandler _attackReactionHandler;
        public NPCBrainController NPCBrainController => _npcBrainController;
        public NPCAttackReactionHandler AttackReactionHandler => _attackReactionHandler;

        //  2. NPC Interaction
        [Header("References (NPCRootController) - Interaction")]
        [SerializeField] private NPCInteractionHandler _npcInteractionHandler;
        public NPCInteractionHandler NPCInteractionHandler => _npcInteractionHandler;

        //  3. NPC Input
        public NPCInputHandler NPCInputHandler => this.InputHandler as NPCInputHandler;

        //  4. Common
        [Header("References (NPCRootController) - Common systems")]
        [SerializeField] private NPCDialogueHandler _dialogueHandler;
        [SerializeField] private NPCQuestHandler _questHandler;
        [SerializeField] private NPCQuestRewardHandler _questRewardHandler;
        public NPCDialogueHandler DialogueHandler => _dialogueHandler;
        public NPCQuestHandler QuestHandler => _questHandler;
        public NPCQuestRewardHandler QuestRewardHandler => _questRewardHandler;

        //  5. Optional Defeat Rewards
        [Header("References (NPCRootController) - Optional Defeat Rewards")]
        [SerializeField]
        private CharacterRewardDropProvider _rewardDropProvider;
        public CharacterRewardDropProvider RewardDropProvider => _rewardDropProvider;

        //  6. Other optional systems
        [Header("References (NPCRootController) - Other optional systems")]
        [SerializeField] private NPCShopHandler _shopHandler;
        [SerializeField] private NPCSkillTrainingHandler _skillTrainingHandler;
        public NPCShopHandler ShopHandler => _shopHandler;
        public NPCSkillTrainingHandler SkillTrainingHandler => _skillTrainingHandler;

        // --- Data / Configs ---
        public NPCProfile NPCProfile => this.TypedProfile;

        // --- Runtime ---
        [Header("Runtime - Faction")]
        [SerializeField] private CharacterFaction _runtimeFaction = CharacterFaction.None;
        public override CharacterFaction Faction => _runtimeFaction;

        // --- Events ---
        public event Action<CharacterFaction, CharacterFaction> OnFactionChanged;

        // --- Public APIs ---
        public void SetRuntimeFaction(CharacterFaction faction)
        {
            if (faction != CharacterFaction.None && faction != CharacterFaction.Neutral && faction != CharacterFaction.Ally && faction != CharacterFaction.Enemy)
            {
                Debug.LogWarning($"[{this.gameObject.name}.{nameof(NPCRootController)}] Invalid NPC runtime faction: {faction}.", this);
                return;
            }

            if (this.Faction == faction) return;

            CharacterFaction previousFaction = _runtimeFaction;

            _runtimeFaction = faction;

            this.OnFactionChanged?.Invoke(previousFaction, faction);
        }
        private void ResetRuntimeFaction()
        {
            _runtimeFaction = this.NPCProfile != null
                ? this.NPCProfile.Faction
                : CharacterFaction.None;
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.NPCBrainController     == null) _npcBrainController    = this.GetComponentInChildren<NPCBrainController>(true);
            if (this.NPCInteractionHandler  == null) _npcInteractionHandler = this.GetComponentInChildren<NPCInteractionHandler>(true);


            if (this.RewardDropProvider == null) _rewardDropProvider = this.GetComponentInChildren<CharacterRewardDropProvider>(true);
        }
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.NPCBrainController == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(NPCRootController)}] {nameof(this.NPCBrainController)} reference is not assigned.", this);
            }
            if (this.NPCInteractionHandler == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(NPCRootController)}] {nameof(this.NPCInteractionHandler)} reference is not assigned.", this);
            }
            if (this.NPCInputHandler == null)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(NPCRootController)}] {nameof(this.NPCInputHandler)} reference is not assigned.", this);
            }

            if (this.NPCProfile != null && this.NPCProfile.Faction != CharacterFaction.None)
            {
                Debug.LogError($"[{this.gameObject.name}.{nameof(NPCRootController)}] NPC faction must be {CharacterFaction.None}.", this);
            }
        }
        protected override void InitializeInternalState()
        {
            base.InitializeInternalState();

            this.ResetRuntimeFaction();
        }
        protected override void BindInternalReferences()
        {
            base.BindInternalReferences();

            this.NPCBrainController?.Bind(this);
            this.NPCInteractionHandler?.Bind(this);
            this.DialogueHandler?.Bind(this);
            this.QuestHandler?.Bind(this);
            this.QuestRewardHandler?.Bind(this);

            this.RewardDropProvider?.Bind(this);

            this.ShopHandler?.Bind(this);
            this.SkillTrainingHandler?.Bind(this);
        }
        protected override void UnbindInternalReferences()
        {
            base.UnbindInternalReferences();

            this.SkillTrainingHandler?.Unbind(this);
            this.ShopHandler?.Unbind(this);

            this.RewardDropProvider?.Unbind(this);

            this.QuestRewardHandler?.Unbind(this);
            this.QuestHandler?.Unbind(this);
            this.DialogueHandler?.Unbind(this);
            this.NPCInteractionHandler?.Unbind(this);
            this.NPCBrainController?.Unbind(this);
        }
    }
}
