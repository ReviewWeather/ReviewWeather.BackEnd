using ReviewWeather.Domain.Enums;

namespace ReviewWeather.Domain.Entities
{
    public class Review
    {
        public long Id { get; set; }

        public long PullRequestId { get; set; }

        public PullRequest PullRequest { get; set; } = null!;

        public long ReviewerId { get; set; }

        public User Reviewer { get; set; } = null!;

        public ReviewState State { get; set; }

        public DateTimeOffset? SubmittedAt { get; set; }
    }
}
