using UnityEngine;

namespace FlameOfTheLost
{
    public abstract class CharacterInputHandler : CharacterBehaviourControllerBase, 
        ICharacterRefreshable,
        ICharacterDeathDisableable
    {
        // --- States ---
        //  1. References
        protected CharacterMovementHandler MovementHandler => this.CharacterRootController.MovementHandler;
        protected CharacterDodgeController DodgeController => this.CharacterRootController.DodgeController;
        protected CharacterCombatController CombatController => this.CharacterRootController.CombatController;
        protected CharacterCombatLoadoutController CombatLoadoutController => this.CharacterRootController.CombatLoadoutController;

        //  2. Input block(s)
        protected bool IsInputBlocked
        {
            get
            {
                if (this.IsDeathDisabled) return true;
                if (this.IsHitSequenceInputBlocked) return true;
                if (this.DodgeController != null && this.DodgeController.ShouldBlockOtherInputs) return true;

                return false;
            }
        }

        //  3. Movement Input
        public Vector2 MoveInput { get; private set; }

        //  4. Hit Sequence Input Block state (Runtime)
        [Header("Hit Sequence Input Block (Runtime)")]
        [SerializeField] private bool _isHitSequenceInputBlocked;
        public bool IsHitSequenceInputBlocked
        {
            get => _isHitSequenceInputBlocked;
            private set => _isHitSequenceInputBlocked = value;
        }

        //  5. Death Disable state (Runtime)
        [Header("Death Disable (Runtime)")]
        [SerializeField] private bool _isDeathDisabled;
        public bool IsDeathDisabled
        {
            get => _isDeathDisabled;
            private set => _isDeathDisabled = value;
        }

        // --- Public APIs ---
        //  0. ICharacterRefreshable implementation
        public virtual int RefreshmentConfigurePriority => 100;
        public virtual void RefreshCharacter(CharacterRefreshContext context)
        {
            this.IsDeathDisabled = false;
            this.ClearMoveInput();
        }

        //  1. ICharacterDeathDisableable implementation
        public virtual int DeathDisablePriority => 10;
        public virtual void DisableAfterCharacterDeath(CharacterDeathContext context)
        {
            this.IsDeathDisabled = true;
            this.ClearMoveInput();
        }

        //  2. Hit Sequence Input Block APIs
        public void BlockInputForHitSequence()
        {
            this.IsHitSequenceInputBlocked = true;
            this.ClearMoveInput();
        }
        public void ClearHitSequenceInputBlock()
        {
            this.IsHitSequenceInputBlocked = false;
        }

        //  3. Movement Input APIs
        public virtual void SetMoveInput(Vector2 moveInput)
        {
            if (this.IsDeathDisabled || this.IsHitSequenceInputBlocked)
            {
                moveInput = Vector2.zero;
            }

            this.MoveInput = moveInput;

            if (this.MovementHandler == null) return;

            this.MovementHandler.RawMovementInput = moveInput;
        }
        public virtual void ClearMoveInput()
        {
            this.SetMoveInput(Vector2.zero);
        }

        //  4. Dodging Input APIs
        public virtual void RequestDodge()
        {
            //if (this.IsInputBlocked) return;
            if (this.IsDeathDisabled || this.IsHitSequenceInputBlocked) return;

            this.DodgeController?.TryDodge(this.MoveInput);
        }

        //  5. Combat Input APIs
        //      5.1. Attack Input
        public virtual void RequestNormalAttack(AttackSide attackSide)
        {
            if (this.IsInputBlocked) return;
            this.CombatController?.TryDoNormalAttack(attackSide);
        }

        public virtual void RequestSpecialAttack(AttackSide attackSide)
        {
            if (this.IsInputBlocked) return;
            this.CombatController?.TryDoSpecialAttack(attackSide);
        }

        //      5.2. Combat Loadout Input
        public virtual void RequestCycleWeapon(int direction)
        {
            if (this.IsInputBlocked) return;
            this.CombatLoadoutController?.TryCycleWeaponEntry(direction);
        }

        public virtual void RequestQuickEquipWeapon()
        {
            if (this.IsInputBlocked) return;
            this.CombatLoadoutController?.TryQuickEquipWeapon();
        }

        public virtual void RequestCycleConsumableItem(int direction)
        {
            if (this.IsInputBlocked) return;
            this.CombatLoadoutController?.TryCycleConsumableItemEntry(direction);
        }

        public virtual void RequestConsumeConsumableItem()
        {
            if (this.IsInputBlocked) return;
            this.CombatLoadoutController?.TryConsumeConsumableItem();
        }

        public virtual void RequestSetActiveWeaponSpecialSkill(SkillProfile skill)
        {
            if (this.IsInputBlocked) return;
            if (skill == null) return;

            this.CombatLoadoutController?.TrySetActiveEquippedWeaponActiveSpecialSkill(skill);
        }
    }
}