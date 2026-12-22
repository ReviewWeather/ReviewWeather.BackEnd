using ReviewWeather.Application.DTOs;
using ReviewWeather.Application.Interfaces;

namespace ReviewWeather.Tests.TestSupport;

/// <summary>
/// Plays the role of GitHub in tests: it returns whatever the test puts into it, without any network call.
/// </summary>
public class FakeGitHubGateway : IGitHubGateway
{
    public GitHubRepositoryDto? Repository { get; set; }

    public List<GitHubPullRequestDto> PullRequests { get; } = [];

    /// <summary>Pull request number → its reviews.</summary>
    public Dictionary<int, List<GitHubReviewDto>> Reviews { get; } = [];

    /// <summary>When set, asking for reviews fails with this exception.</summary>
    public Exception? ReviewsError { get; set; }

    public Task<GitHubRepositoryDto?> GetRepositoryAsync(string owner, string repo) =>
        Task.FromResult(Repository);

    public Task<IReadOnlyList<GitHubPullRequestDto>> GetPullRequestsAsync(string owner, string repo) =>
        Task.FromResult<IReadOnlyList<GitHubPullRequestDto>>(PullRequests);

    public Task<IReadOnlyList<GitHubReviewDto>> GetPullRequestReviewsAsync(string owner, string repo, int number) =>
        ReviewsError == null
            ? Task.FromResult<IReadOnlyList<GitHubReviewDto>>(Reviews.GetValueOrDefault(number, []))
            : Task.FromException<IReadOnlyList<GitHubReviewDto>>(ReviewsError);

    public Task<IReadOnlyList<GitHubRepositoryDto>> GetAllRepositoriesAsync() =>
        throw new NotSupportedException();
}
