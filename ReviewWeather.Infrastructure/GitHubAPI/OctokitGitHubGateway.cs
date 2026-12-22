using Octokit;
using ReviewWeather.Application.DTOs;
using ReviewWeather.Application.Interfaces;
using ReviewWeather.Domain.Enums;

namespace ReviewWeather.Infrastructure.GitHubAPI;

public class OctokitGitHubGateway(IGitHubClient github) : IGitHubGateway
{
    public async Task<IReadOnlyList<GitHubPullRequestDto>> GetPullRequestsAsync(string owner, string repo)
    {
        var request = new PullRequestRequest { State = ItemStateFilter.All };

        var pullRequests = await github.PullRequest.GetAllForRepository(owner, repo, request);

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

    public async Task<IReadOnlyList<GitHubReviewDto>> GetPullRequestReviewAsync(string owner, string repo, int number)
    {
        var reviews = await github.PullRequest.Review.GetAll(owner, repo, number);

        return reviews
            .Select(r => new GitHubReviewDto(
                Id: r.Id,
                Reviewer: GithubOctokitMappings.MapUser(r.User),
                State: GithubOctokitMappings.MapReviewState(r.State.Value),
                SubmittedAt: r.SubmittedAt
            )).ToList();
    }

    public async Task<GitHubRepositoryDto?> GetRepositoryAsync(string owner, string repo)
    {
        try
        {
            var repository = await github.Repository.Get(owner, repo);

            return new GitHubRepositoryDto
            {
                Id = repository.Id,
                Name = repository.Name,
                Owner = repository.Owner.Login,
            };
        }
        catch (NotFoundException)
        {
            return null;
        }
    }
    // For future developments
    public async Task<IReadOnlyList<GitHubRepositoryDto>> GetAllRepositories()
    {
        var repositories = await github.Repository.GetAllForCurrent();

        return repositories
            .Select(r => new GitHubRepositoryDto
            {
                Owner = r.Owner.Login,
                Name = r.Name,
                Id = r.Id
            }).ToList();
    }
}