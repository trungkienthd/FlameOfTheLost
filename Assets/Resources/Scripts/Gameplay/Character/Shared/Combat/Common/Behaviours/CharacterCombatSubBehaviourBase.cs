namespace FlameOfTheLost
{
    public abstract class CharacterCombatSubBehaviourBase : FOTLSubBehaviour<CharacterCombatController>
    {
        protected CharacterCombatController CombatController => this.BrainBehaviour;
        internal CharacterRootController CharacterRootController => this.CombatController?.GetCharacter();
        public string CharacterName => this.CombatController != null ? this.CombatController.CharacterName : this.gameObject.name;
    }
}
