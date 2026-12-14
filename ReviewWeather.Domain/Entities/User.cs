using ReviewWeather.Domain.Enums;

namespace ReviewWeather.Domain.Entities
{
    public class User
    {
        public long Id { get; set; }

        public required string Login { get; set; }

        public UserType Type { get; set; }

        public bool IsTeamMember { get; set; }

        public ICollection<PullRequest> AuthoredPullRequests { get; set; } = [];

        public ICollection<Review> Reviews { get; set; } = [];
    }
}
