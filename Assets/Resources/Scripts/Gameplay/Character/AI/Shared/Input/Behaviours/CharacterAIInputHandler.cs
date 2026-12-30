using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class CharacterAIInputHandler : CharacterInputHandler
    {
        // --- References ---
        protected CharacterAIRootController CharacterAIRootController => this.CharacterRootController as CharacterAIRootController;

        protected CharacterAIBrainController BrainController => this.CharacterAIRootController != null
            ? this.CharacterAIRootController.BrainController
            : null;

        // --- Public APIs ---
        public bool TryRequestNormalAttack(AttackSide attackSide)
        {
            if (this.IsInputBlocked) return false;

            return this.CombatController != null && this.CombatController.TryDoNormalAttack(attackSide);
        }

        public bool TryRequestSpecialAttack(AttackSide attackSide)
        {
            if (this.IsInputBlocked) return false;

            return this.CombatController != null && this.CombatController.TryDoSpecialAttack(attackSide);
        }

        public bool TryRequestDodge(Vector2 direction)
        {
            if (this.IsInputBlocked) return false;

            if (this.CombatController != null && this.CombatController.IsInAttackWindow) return false;

            return this.DodgeController != null && this.DodgeController.TryDodge(direction);
        }

        public bool TryRequestQuickEquipWeapon()
        {
            if (this.IsInputBlocked) return false;

            return this.CombatLoadoutController != null && this.CombatLoadoutController.TryQuickEquipWeapon();
        }

        public bool TryRequestSetActiveWeaponSpecialSkill(SkillProfile skill)
        {
            if (this.IsInputBlocked) return false;
            if (skill == null) return false;

            return this.CombatLoadoutController != null && this.CombatLoadoutController.TrySetActiveEquippedWeaponActiveSpecialSkill(skill);
        }

        // --- FOTLMonoBehaviour Overrides ---
        protected override void ValidateInternalReferences()
        {
            base.ValidateInternalReferences();

            if (this.CharacterAIRootController == null)
            {
                Debug.LogError($"[{this.CharacterName}.{this.GetType().Name}] AI Input requires a {nameof(CharacterAIRootController)}.", this);
            }
        }
    }
}