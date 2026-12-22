namespace ReviewWeather.Domain.Entities
{
    public class Repository
    {
        public long Id { get; set; }

        public required string Owner { get; set; }

        public required string Name { get; set; }

        public bool IsTracked { get; set; }

        public DateTimeOffset? LastSyncedAt { get; set; }

        public ICollection<PullRequest> PullRequests { get; set; } = [];
        public ICollection<SyncRun> SyncRuns { get; set; } = [];
    }
}
