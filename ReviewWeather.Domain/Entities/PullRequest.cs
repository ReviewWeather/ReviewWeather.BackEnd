using ReviewWeather.Domain.Enums;

namespace ReviewWeather.Domain.Entities
{
    public class PullRequest
    {
        public long Id { get; set; }

        public long RepositoryId { get; set; }

        public Repository Repository { get; set; } = null!;

        public int Number { get; set; }

        public required string Title { get; set; }

        public long AuthorId { get; set; }

        public User Author { get; set; } = null!;

        public PullRequestState State { get; set; }

        public bool IsDraft { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public DateTimeOffset? ReadyForReviewAt { get; set; }

        public DateTimeOffset? MergedAt { get; set; }

        public DateTimeOffset? ClosedAt { get; set; }

        public DateTimeOffset UpdatedAt { get; set; }

        public ICollection<Review> Reviews { get; set; } = [];
    }
}
