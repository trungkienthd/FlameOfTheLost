namespace FlameOfTheLost
{
    public abstract class NPCBehaviourBase : CharacterBehaviourBase<NPCRootController>
    {
        protected NPCRootController NPCRootController => this.TypedRootController;

        public NPCRootController GetNPC() => this.NPCRootController;
    }
}