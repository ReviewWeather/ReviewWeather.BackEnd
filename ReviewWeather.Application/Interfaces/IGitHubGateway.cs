using ReviewWeather.Application.DTOs;

namespace ReviewWeather.Application.Interfaces;

public interface IGitHubGateway
{
    Task<IReadOnlyList<GitHubPullRequestDto>> GetPullRequestsAsync(string owner, string repo);
}
