using ReviewWeather.Domain.Enums;

namespace ReviewWeather.Domain.Entities
{
    public class SyncRun
    {
        // Our own auto-incremented key, not a GitHub ID.
        public int Id { get; set; }

        public DateTimeOffset StartedAt { get; set; }

        public DateTimeOffset? FinishedAt { get; set; }

        public SyncRunStatus Status { get; set; }

        public int PrsFetched { get; set; }

        public string? ErrorMessage { get; set; }
    }
}
