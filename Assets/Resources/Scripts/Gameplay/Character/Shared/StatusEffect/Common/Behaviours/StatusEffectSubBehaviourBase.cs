using System.Collections.Generic;

namespace FlameOfTheLost
{
    public abstract class StatusEffectSubBehaviourBase : FOTLSubBehaviour<StatusEffectController>
    {
        protected StatusEffectController StatusEffectController => this.BrainBehaviour;

        protected CharacterRootController CharacterRootController => this.StatusEffectController?.GetCharacter();

        protected CharacterStatusEffectConfig Config => this.StatusEffectController?.Config;

        protected CharacterStatusEffectGuardConfig GuardConfig => this.Config?.GuardConfig;

        protected IReadOnlyList<RuntimeStatusEffect> RuntimeStatusEffects => this.StatusEffectController.RuntimeStatusEffects;
    }
}