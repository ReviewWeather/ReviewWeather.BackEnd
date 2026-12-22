using Octokit;
using ReviewWeather.Application.DTOs;
using ReviewWeather.Domain.Enums;

namespace ReviewWeather.Infrastructure.GitHubAPI
{
    internal static class GithubOctokitMappings
    {
        // GitHub's own stand-in for deleted accounts: https://github.com/ghost
        private static readonly GitHubUserDto GhostUser = new(Id: 10137, Login: "ghost", Type: UserType.User);

        internal static ReviewState MapReviewState(PullRequestReviewState state) => state switch
        {
            PullRequestReviewState.Approved => ReviewState.Approved,
            PullRequestReviewState.ChangesRequested => ReviewState.ChangesRequested,
            PullRequestReviewState.Pending => ReviewState.Pending,
            PullRequestReviewState.Commented => ReviewState.Commented,
            PullRequestReviewState.Dismissed => ReviewState.Dismissed,
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, "Unknown review state")
        };

        /// <summary>GitHub sends no user when the account was deleted.</summary>
        internal static GitHubUserDto MapUser(User? user) =>
            user == null
                ? GhostUser
                : new(Id: user.Id, Login: user.Login, Type: MapUserType(user.Type));

        internal static GitHubRepositoryDto MapRepository(Repository repository) =>
            new(Id: repository.Id, Owner: repository.Owner.Login, Name: repository.Name);

        internal static PullRequestState MapState(ItemState state) => state switch
        {
            ItemState.Open => PullRequestState.Open,
            ItemState.Closed => PullRequestState.Closed,
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, "Unknown PR state")
        };

        internal static UserType MapUserType(AccountType? type) => type switch
        {
            AccountType.Bot => UserType.Bot,
            AccountType.Organization => UserType.Organization,
            _ => UserType.User
        };
    }
}
