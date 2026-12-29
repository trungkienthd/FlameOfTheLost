using UnityEngine;

namespace FlameOfTheLost
{
    public class CharacterVisualAttackAnimationHandler : CharacterVisualSubBehaviourBase
    {
        // --- Data ---
        [Header("Data - Placeholder Animation")]
        [SerializeField] private CharacterAttackAnimationProfile _placeholderProfile;
        private CharacterAttackAnimationProfile PlaceholderProfile => _placeholderProfile;

        // --- Public APIs ---
        public bool CanApplyAttackOverrides(RuntimeSkill skill, AttackSide side)
        {
            if (!this.IsBound || skill == null) return false;

            if (this.PlaceholderProfile == null || this.PlaceholderProfile.Elements == null || this.PlaceholderProfile.Elements.Count == 0)
            {
                return false;
            }

            var placeholder = this.PlaceholderProfile.Elements[0];
            if (placeholder == null || !placeholder.GetFacingAnimationClipSet().IsValid) return false;

            var element = skill.AttackAnimationClipHitboxSetProfile;

            return element != null && element.GetFacingAnimationClipSet(side).IsValid;
        }

        public void ApplyAttackOverridesTo(AnimatorOverrideController overrideController, RuntimeSkill runtimeSkill, WeaponProfile weapon, AttackSide attackSideType)
        {
            if (!this.EnsureBound()) return;

            if (overrideController == null) return;

            if (!this.CanApplyAttackOverrides(runtimeSkill, attackSideType)) return;

            CharacterAttackAnimationClipHitboxSetProfile element = runtimeSkill.AttackAnimationClipHitboxSetProfile;

            CharacterAttackAnimationClipHitboxSetProfile placeholderElement = this.PlaceholderProfile.Elements[0];

            CharacterAnimationOverrideUtility.ApplyFacingClipSetOverride
            (
                overrideController: overrideController,
                placeholderSet: placeholderElement.GetFacingAnimationClipSet(),
                targetSet: element.GetFacingAnimationClipSet(attackSideType)
            );
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void CacheInternalReferences()
        {
            base.CacheInternalReferences();

            if (this.PlaceholderProfile == null) _placeholderProfile = Resources.Load<CharacterAttackAnimationProfile>("Data/Animations/Characters/Attack/Generic/AniAtk_Generic");
        }
    }
}
