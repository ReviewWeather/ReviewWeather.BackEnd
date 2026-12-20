namespace ReviewWeather.Application.DTOs
{
    public class GitHubRepositoryDto
    {
        public long Id { get; set; }

        public  string? Owner { get; set; }

        public  string? Name { get; set; }

        public bool IsTracked { get; set; }

        public DateTimeOffset? LastSyncedAt { get; set; }
    }
}
