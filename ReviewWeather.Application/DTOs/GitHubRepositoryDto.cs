namespace ReviewWeather.Application.DTOs
{
    public class GitHubRepositoryDto
    {
        public long Id { get; set; }

        public required string Owner { get; set; }

        public required string Name { get; set; }

    }
}
