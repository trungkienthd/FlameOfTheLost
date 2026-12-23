namespace FlameOfTheLost
{
    public abstract class CandidateLoadoutSubPanelSubBehaviourBase : FOTLSubBehaviour<CandidateLoadoutSubPanelController>
    {
        protected CandidateLoadoutSubPanelController CandidateLoadoutSubPanelController => this.BrainBehaviour;
    }
}