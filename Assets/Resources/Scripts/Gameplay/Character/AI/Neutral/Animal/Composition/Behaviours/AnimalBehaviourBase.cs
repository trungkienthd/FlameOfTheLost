namespace FlameOfTheLost
{
    public abstract class AnimalBehaviourBase : CharacterBehaviourBase<AnimalRootController>
    {
        protected AnimalRootController AnimalRootController => this.TypedRootController;

        public AnimalRootController GetAnimal() => this.AnimalRootController;
    }
}