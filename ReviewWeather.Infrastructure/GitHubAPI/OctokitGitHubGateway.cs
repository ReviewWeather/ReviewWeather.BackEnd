using Octokit;
using ReviewWeather.Application.DTOs;
using ReviewWeather.Application.Interfaces;
using ReviewWeather.Domain.Enums;

namespace ReviewWeather.Infrastructure.GitHubAPI;

public class OctokitGitHubGateway : IGitHubGateway
{
    private readonly IGitHubClient _github;

    public OctokitGitHubGateway(IGitHubClient github)
    {
        _github = github;
    }

    public async Task<IReadOnlyList<GitHubPullRequestDto>> GetPullRequestsAsync(string owner, string repo)
    {
        var request = new PullRequestRequest { State = ItemStateFilter.All };

        var pullRequests = await _github.PullRequest.GetAllForRepository(owner, repo, request);

        return pullRequests
            .Select(pr => new GitHubPullRequestDto(
                Id: pr.Id,
                Number: pr.Number,
                Title: pr.Title,
                Author: MapUser(pr.User),
                State: MapState(pr.State.Value),
                IsDraft: pr.Draft,
                CreatedAt: pr.CreatedAt,
                UpdatedAt: pr.UpdatedAt,
                ClosedAt: pr.ClosedAt,
                MergedAt: pr.MergedAt))
            .ToList();
    }

    private static GitHubUserDto MapUser(User user) =>
        new(Id: user.Id, Login: user.Login, Type: MapUserType(user.Type));

    private static PullRequestState MapState(ItemState state) => state switch
    {
        ItemState.Open => PullRequestState.Open,
        ItemState.Closed => PullRequestState.Closed,
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, "Unknown PR state")
    };

    private static UserType MapUserType(AccountType? type) => type switch
    {
        AccountType.Bot => UserType.Bot,
        AccountType.Organization => UserType.Organization,
        _ => UserType.User
    };
}
