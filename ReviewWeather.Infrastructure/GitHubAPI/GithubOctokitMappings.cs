using Octokit;
using ReviewWeather.Application.DTOs;
using ReviewWeather.Domain.Enums;

namespace ReviewWeather.Infrastructure.GitHubAPI
{
    internal static class GithubOctokitMappings
    {
        internal static ReviewState MapReviewState(PullRequestReviewState state) => state switch
        {
            PullRequestReviewState.Approved => ReviewState.Approved,
            PullRequestReviewState.ChangesRequested => ReviewState.ChangesRequested,
            PullRequestReviewState.Pending => ReviewState.Pending,
            PullRequestReviewState.Commented => ReviewState.Commented,
            PullRequestReviewState.Dismissed => ReviewState.Dismissed,
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, "Unknow Review state")
        };

        internal static GitHubUserDto MapUser(User user) =>
            new(Id: user.Id, Login: user.Login, Type: MapUserType(user.Type));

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
