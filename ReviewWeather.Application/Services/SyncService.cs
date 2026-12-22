using Microsoft.Extensions.Logging;
using ReviewWeather.Application.DTOs;
using ReviewWeather.Application.Interfaces;
using ReviewWeather.Application.Results;
using ReviewWeather.Domain.Entities;
using ReviewWeather.Domain.Enums;

namespace ReviewWeather.Application.Services
{
    public class SyncService(
        IRepository repository,
        IGitHubGateway gitHubGateway,
        ILogger<SyncService> logger) : ISyncService
    {
        public async Task<SyncResult> SyncRepositoryAsync(long id)
        {
            var repo = await repository.GetByIdAsync<Repository>(id);

            if (repo == null)
            {
                return SyncResult.RepositoryNotFound();
            }

            var gitHubRepo = await gitHubGateway.GetRepositoryAsync(repo.Owner, repo.Name);

            if (gitHubRepo == null || gitHubRepo.Id != repo.Id)
            {
                return SyncResult.NotFoundOnGitHub();
            }

            repo.Owner = gitHubRepo.Owner;
            repo.Name = gitHubRepo.Name;

            var prDtos = await gitHubGateway.GetPullRequestsAsync(repo.Owner, repo.Name);

            foreach (var prDto in prDtos)
            {
                await SyncPullRequestAsync(repo, prDto);
            }

            repo.LastSyncedAt = DateTimeOffset.UtcNow;

            await repository.SaveChangesAsync();

            logger.LogInformation(
                "Synced {PullRequestCount} pull requests of {Owner}/{Name}",
                prDtos.Count, repo.Owner, repo.Name);

            return SyncResult.Completed(prDtos.Count);
        }

        private async Task SyncPullRequestAsync(Repository repo, GitHubPullRequestDto prDto)
        {
            await UpsertUserAsync(prDto.Author);
            await UpsertPullRequestAsync(prDto, repo.Id);

            var reviewDtos = await gitHubGateway.GetPullRequestReviewsAsync(repo.Owner, repo.Name, prDto.Number);
            foreach (var reviewDto in reviewDtos.Where(r => r.State != ReviewState.Pending))
            {
                await UpsertUserAsync(reviewDto.Reviewer);
                await UpsertReviewAsync(reviewDto, prDto.Id);
            }
        }


        private async Task UpsertUserAsync(GitHubUserDto userDto)
        {
            var user = await repository.GetByIdAsync<User>(userDto.Id);

            if (user == null)
            {
                user = new User
                {
                    Id = userDto.Id,
                    Login = userDto.Login,
                    IsTeamMember = userDto.Type == UserType.User
                };

                await repository.AddAsync(user);
            }

            user.Login = userDto.Login;
            user.Type = userDto.Type;
        }

        private async Task UpsertPullRequestAsync(GitHubPullRequestDto prDto, long repositoryId)
        {
            var pr = await repository.GetByIdAsync<PullRequest>(prDto.Id);

            if (pr == null)
            {
                pr = new PullRequest
                {
                    Id = prDto.Id,
                    RepositoryId = repositoryId,
                    AuthorId = prDto.Author.Id,
                    Number = prDto.Number,
                    Title = prDto.Title,
                    CreatedAt = prDto.CreatedAt
                };

                await repository.AddAsync(pr);
            }

            pr.Title = prDto.Title;
            pr.State = prDto.State;
            pr.IsDraft = prDto.IsDraft;
            pr.ReadyForReviewAt = prDto.IsDraft ? null : prDto.CreatedAt;
            pr.UpdatedAt = prDto.UpdatedAt;
            pr.ClosedAt = prDto.ClosedAt;
            pr.MergedAt = prDto.MergedAt;
        }

        private async Task UpsertReviewAsync(GitHubReviewDto reviewDto, long pullRequestId)
        {
            var review = await repository.GetByIdAsync<Review>(reviewDto.Id);

            if (review == null)
            {
                review = new Review
                {
                    Id = reviewDto.Id,
                    PullRequestId = pullRequestId,
                    ReviewerId = reviewDto.Reviewer.Id
                };

                await repository.AddAsync(review);
            }

            review.State = reviewDto.State;
            review.SubmittedAt = reviewDto.SubmittedAt;
        }
    }
}
