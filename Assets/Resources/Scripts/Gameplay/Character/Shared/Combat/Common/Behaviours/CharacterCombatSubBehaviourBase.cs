namespace FlameOfTheLost
{
    public abstract class CharacterCombatSubBehaviourBase : FOTLSubBehaviour<CharacterCombatController>
    {
        protected CharacterCombatController CombatController => this.BrainBehaviour;
        protected CharacterRootController CharacterRootController => this.CombatController?.GetCharacter();
        protected string CharacterName => this.CombatController != null ? this.CombatController.CharacterName : this.gameObject.name;
    }
}
