using Microsoft.EntityFrameworkCore;
using ReviewWeather.Application.DTOs;
using ReviewWeather.Application.Interfaces;
using ReviewWeather.Application.Results;
using ReviewWeather.Domain.Entities;

namespace ReviewWeather.Application.Services
{
    public class RepositoryService(IGitHubGateway gitHubGateway, IRepository repository) : IRepositoryService
    {
        private readonly IGitHubGateway gitHubGateway = gitHubGateway;
        private readonly IRepository repository = repository;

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

        public IReadOnlyList<RepositoryDto> GetAllAsync()
        {
            var repositories =  repository.All<Repository>()
                .Select(r => ToDto(r)).ToList();

            return repositories;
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

        private static RepositoryDto ToDto(Repository repo) =>
            new(repo.Id, repo.Owner, repo.Name, repo.IsTracked, repo.LastSyncedAt);
    }
}
