
namespace FlameOfTheLost
{
    public readonly struct WorldRefreshContext
    {
        public WorldRefreshReason Reason { get; }

        public bool IsSaveReload => this.Reason == WorldRefreshReason.SaveReload;

        public bool IsPlayerRespawn => this.Reason == WorldRefreshReason.PlayerRespawn;

        public bool IsSceneArrival => this.Reason == WorldRefreshReason.SceneArrival;

        public bool IsInitialSceneEntry => this.Reason == WorldRefreshReason.InitialSceneEntry;

        public WorldRefreshContext(WorldRefreshReason reason)
        {
            this.Reason = reason;
        }

        // Compatibility with existing callers.
        public WorldRefreshContext(bool isSaveReload, bool isPlayerRespawn)
        {
            this.Reason = isPlayerRespawn
                ? WorldRefreshReason.PlayerRespawn
                : isSaveReload
                    ? WorldRefreshReason.SaveReload
                    : WorldRefreshReason.InitialSceneEntry;
        }
    }
}
