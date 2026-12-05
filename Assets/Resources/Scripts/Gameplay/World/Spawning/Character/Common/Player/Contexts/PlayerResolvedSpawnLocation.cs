namespace FlameOfTheLost
{
    public readonly struct PlayerResolvedSpawnLocation
    {
        public CharacterSpawnPointController SpawnPoint { get; }

        public CharacterRefreshOrigin Source { get; }

        public CharacterRefreshTarget Target { get; }

        public int ProgressionIndex => this.SpawnPoint != null && this.SpawnPoint.Profile != null
            ? this.SpawnPoint.Profile.ProgressionIndex
            : 0;

        public bool IsValid => this.SpawnPoint != null;

        public PlayerResolvedSpawnLocation(CharacterSpawnPointController spawnPoint, CharacterRefreshOrigin source, CharacterRefreshTarget target)
        {
            this.SpawnPoint = spawnPoint;
            this.Source = source;
            this.Target = target;
        }
    }
}
