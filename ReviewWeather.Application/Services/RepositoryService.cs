using Microsoft.EntityFrameworkCore;
using ReviewWeather.Application.DTOs;
using ReviewWeather.Application.Interfaces;
using ReviewWeather.Application.Results;
using ReviewWeather.Domain.Entities;
using ReviewWeather.Domain.Enums;

namespace ReviewWeather.Application.Services
{
    public class RepositoryService(IGitHubGateway gitHubGateway, IRepository repository) : IRepositoryService
    {
        public async Task<AddRepositoryResult> AddRepositoryAsync(string owner, string name)
        {
            var repoDto = await gitHubGateway.GetRepositoryAsync(owner, name);

            if (repoDto == null)
            {
                return AddRepositoryResult.NotFoundOnGitHub();
            }

            var repo = await repository.GetByIdAsync<Repository>(repoDto.Id);

            if (repo == null)
            {
                var newRepository = new Repository
                {
                    Id = repoDto.Id,
                    Owner = repoDto.Owner,
                    Name = repoDto.Name,
                    IsTracked = true
                };

                await repository.AddAsync(newRepository);
                await repository.SaveChangesAsync();

                return AddRepositoryResult.Added(ToDto(newRepository));
            }

            if (repo.IsTracked)
            {
                return AddRepositoryResult.AlreadyTracked(ToDto(repo));
            }

            repo.IsTracked = true;
            await repository.SaveChangesAsync();

            return AddRepositoryResult.Added(ToDto(repo));
        }

        public async Task<RepositoryDto?> GetByIdAsync(long id)
        {
            var repo = await repository.GetByIdAsync<Repository>(id);

            return repo == null ? null : ToDto(repo);
        }

        public async Task<IReadOnlyList<RepositoryDto>> GetAllAsync()
        {
            return await repository.AllReadOnly<Repository>()
                .OrderBy(r => r.Owner)
                .ThenBy(r => r.Name)
                .Select(r => new RepositoryDto(r.Id, r.Owner, r.Name, r.IsTracked, r.LastSyncedAt))
                .ToListAsync();
        }

        public async Task<IReadOnlyList<PullRequestDto>?> GetPullRequestsAsync(long repositoryId)
        {
            var repositoryExists = await repository.AllReadOnly<Repository>()
                .AnyAsync(r => r.Id == repositoryId);

            if (!repositoryExists)
            {
                return null;
            }

            return await repository.AllReadOnly<PullRequest>()
                .Where(pr => pr.RepositoryId == repositoryId)
                .OrderByDescending(pr => pr.CreatedAt)
                .Select(pr => new PullRequestDto(
                    pr.Id,
                    pr.Number,
                    pr.Title,
                    pr.Author.Login,
                    pr.State,
                    pr.IsDraft,
                    pr.CreatedAt,
                    pr.UpdatedAt,
                    pr.ReadyForReviewAt,
                    pr.MergedAt,
                    pr.ClosedAt))
                .ToListAsync();
        }

        public async Task<IReadOnlyList<PullRequestDto>?> GetWaitingPullRequestsAsync(long repositoryId)
        {
            var repositoryExists = await repository.AllReadOnly<Repository>()
                .AnyAsync(r => r.Id == repositoryId);

            if (!repositoryExists)
            {
                return null;
            }

            var pullRequests = await repository.AllReadOnly<PullRequest>()
                .Where(pr => !pr.IsDraft
                             && pr.RepositoryId == repositoryId
                             && pr.State == PullRequestState.Open
                             && !pr.Reviews.Any(r => r.Reviewer != pr.Author && r.Reviewer.Type != UserType.Bot))
                .OrderBy(pr => pr.CreatedAt)
                .Select(pr => new PullRequestDto(
                    pr.Id,
                    pr.Number,
                    pr.Title,
                    pr.Author.Login,
                    pr.State,
                    pr.IsDraft,
                    pr.CreatedAt,
                    pr.UpdatedAt,
                    pr.ReadyForReviewAt,
                    pr.MergedAt,
                    pr.ClosedAt))
                .ToListAsync();

            return pullRequests;
        }

        private static RepositoryDto ToDto(Repository repo) =>
            new(repo.Id, repo.Owner, repo.Name, repo.IsTracked, repo.LastSyncedAt);
    }
}
