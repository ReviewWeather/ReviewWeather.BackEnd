using ReviewWeather.Application.DTOs;
using ReviewWeather.Application.Results;

namespace ReviewWeather.Application.Interfaces
{
    public interface IRepositoryService
    {
        Task<AddRepositoryResult> AddRepositoryAsync(string owner, string name);

        Task<RepositoryDto?> GetByIdAsync(long id);

        Task<IReadOnlyList<RepositoryDto>> GetAllAsync();

        Task<IReadOnlyList<PullRequestDto>?> GetPullRequestsAsync(long repositoryId);
        Task<IReadOnlyList<PullRequestDto>?> GetWaitingPullRequestsAsync(long repositoryId);
    }
}
