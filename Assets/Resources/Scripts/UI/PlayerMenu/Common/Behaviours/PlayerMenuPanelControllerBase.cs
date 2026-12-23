namespace FlameOfTheLost
{
    public abstract class PlayerMenuPanelControllerBase : FOTLSubBehaviour<PlayerMenuManager>
    {
        // --- References ---
        protected PlayerMenuManager PlayerMenuManager
            => this.BrainBehaviour;

        // --- Runtime ---
        public bool IsPanelShown => this.gameObject.activeSelf;

        // --- Public APIs ---
        public virtual void ShowPanel()
        {
            this.gameObject.SetActive(true);
        }

        public virtual void HidePanel()
        {
            this.gameObject.SetActive(false);
        }

        public virtual void TogglePanel()
        {
            if (this.IsPanelShown)
            {
                this.HidePanel();
            }
            else
            {
                this.ShowPanel();
            }
        }
    }
}