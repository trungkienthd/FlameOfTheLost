
namespace FlameOfTheLost
{
    public readonly struct WorldRefreshContext
    {
        // --- Properties ---
        public WorldRefreshReason Reason { get; }

        public PlayerSpawnPlacementContext PlayerSpawnContext
        {
            get;
        }

        public bool HasPlayerSpawnContext => this.PlayerSpawnContext.IsValid;

        // --- Refresh Reason Queries ---
        public bool IsSaveReload => this.Reason == WorldRefreshReason.SaveReload;

        public bool IsPlayerRespawn => this.Reason == WorldRefreshReason.PlayerRespawn;

        public bool IsSceneArrival => this.Reason == WorldRefreshReason.SceneArrival;

        public bool IsInitialSceneEntry => this.Reason == WorldRefreshReason.InitialSceneEntry;

        // --- Constructors ---
        public WorldRefreshContext(WorldRefreshReason reason) : this(reason, default)
        {
        }
        public WorldRefreshContext(WorldRefreshReason reason, PlayerSpawnPlacementContext playerSpawnContext)
        {
            this.Reason = reason;
            this.PlayerSpawnContext = playerSpawnContext;
        }
        public WorldRefreshContext(bool isSaveReload, bool isPlayerRespawn) : 
            this
            (
                isPlayerRespawn 
                    ? WorldRefreshReason.PlayerRespawn 
                    : isSaveReload  ? WorldRefreshReason.SaveReload  : WorldRefreshReason.InitialSceneEntry
            )
        {
        }
    }
}
