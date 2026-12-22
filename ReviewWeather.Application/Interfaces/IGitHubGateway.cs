using ReviewWeather.Application.DTOs;

namespace ReviewWeather.Application.Interfaces;

public interface IGitHubGateway
{
    Task<IReadOnlyList<GitHubPullRequestDto>> GetPullRequestsAsync(string owner, string repo);
    Task<IReadOnlyList<GitHubReviewDto>> GetPullRequestReviewsAsync(string owner, string repo, int number);
    Task<GitHubRepositoryDto?> GetRepositoryAsync(string owner, string repo);
    Task<IReadOnlyList<GitHubRepositoryDto>> GetAllRepositoriesAsync();
}
