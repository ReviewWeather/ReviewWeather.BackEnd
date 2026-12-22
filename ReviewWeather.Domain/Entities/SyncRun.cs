using ReviewWeather.Domain.Enums;

namespace ReviewWeather.Domain.Entities
{
    public class SyncRun
    {
        public int Id { get; set; }
        public long RepositoryId { get; set; }
        public Repository Repository { get; set; } = null!;

        public DateTimeOffset StartedAt { get; set; }

        public DateTimeOffset? FinishedAt { get; set; }

        public SyncRunStatus Status { get; set; }

        public int PrsFetched { get; set; }

        public string? ErrorMessage { get; set; }
    }
}
