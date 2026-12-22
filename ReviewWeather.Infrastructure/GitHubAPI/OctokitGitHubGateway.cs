using Octokit;
using ReviewWeather.Application.DTOs;
using ReviewWeather.Application.Exceptions;
using ReviewWeather.Application.Interfaces;
using ReviewWeather.Domain.Enums;

namespace ReviewWeather.Infrastructure.GitHubAPI;

public class OctokitGitHubGateway(IGitHubClient github) : IGitHubGateway
{
    // GitHub returns 30 items per page by default. 100 is the maximum and means fewer requests.
    private static readonly ApiOptions LargestPage = new() { PageSize = 100 };

    public async Task<IReadOnlyList<GitHubPullRequestDto>> GetPullRequestsAsync(string owner, string repo)
    {
        var request = new PullRequestRequest { State = ItemStateFilter.All };

        var pullRequests = await CallGitHubAsync(() =>
            github.PullRequest.GetAllForRepository(owner, repo, request, LargestPage));

        return pullRequests
            .Select(pr => new GitHubPullRequestDto(
                Id: pr.Id,
                Number: pr.Number,
                Title: pr.Title,
                Author: GithubOctokitMappings.MapUser(pr.User),
                State: pr.MergedAt != null
                    ? PullRequestState.Merged
                    : GithubOctokitMappings.MapState(pr.State.Value),
                IsDraft: pr.Draft,
                CreatedAt: pr.CreatedAt,
                UpdatedAt: pr.UpdatedAt,
                ClosedAt: pr.ClosedAt,
                MergedAt: pr.MergedAt))
            .ToList();
    }

    public async Task<IReadOnlyList<GitHubReviewDto>> GetPullRequestReviewsAsync(string owner, string repo, int number)
    {
        var reviews = await CallGitHubAsync(() =>
            github.PullRequest.Review.GetAll(owner, repo, number, LargestPage));

        return reviews
            .Select(r => new GitHubReviewDto(
                Id: r.Id,
                Reviewer: GithubOctokitMappings.MapUser(r.User),
                State: GithubOctokitMappings.MapReviewState(r.State.Value),
                SubmittedAt: r.SubmittedAt))
            .ToList();
    }

    public async Task<GitHubRepositoryDto?> GetRepositoryAsync(string owner, string repo)
    {
        return await CallGitHubAsync(async () =>
        {
            try
            {
                return GithubOctokitMappings.MapRepository(await github.Repository.Get(owner, repo));
            }
            catch (NotFoundException)
            {
                return null;
            }
        });
    }

    // For future developments
    public async Task<IReadOnlyList<GitHubRepositoryDto>> GetAllRepositoriesAsync()
    {
        var repositories = await CallGitHubAsync(() => github.Repository.GetAllForCurrent(LargestPage));

        return repositories
            .Select(GithubOctokitMappings.MapRepository)
            .ToList();
    }

    /// <summary>Runs a GitHub call and translates Octokit's exceptions into our own.</summary>
    private static async Task<T> CallGitHubAsync<T>(Func<Task<T>> call)
    {
        try
        {
            return await call();
        }
        catch (RateLimitExceededException ex)
        {
            throw new GitHubApiException(GitHubError.RateLimited, ex, ex.GetRetryAfterTimeSpan());
        }
        catch (Exception ex) when (ex is SecondaryRateLimitExceededException or AbuseException)
        {
            throw new GitHubApiException(GitHubError.RateLimited, ex);
        }
        catch (Exception ex) when (ex is AuthorizationException or ForbiddenException)
        {
            throw new GitHubApiException(GitHubError.AccessDenied, ex);
        }
        // Any other error from GitHub, no connection, or a timeout.
        catch (Exception ex) when (ex is ApiException or HttpRequestException or TaskCanceledException)
        {
            throw new GitHubApiException(GitHubError.Unavailable, ex);
        }
    }
}
