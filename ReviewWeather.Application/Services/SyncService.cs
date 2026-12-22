using ReviewWeather.Application.DTOs;
using ReviewWeather.Application.Interfaces;
using ReviewWeather.Application.Results;
using ReviewWeather.Domain.Entities;
using ReviewWeather.Domain.Enums;

namespace ReviewWeather.Application.Services
{
    public class SyncService(IRepository repository, IGitHubGateway githubGateway) : ISyncService
    {
        public async Task<SyncResult> SyncRepositoryAsync(long id)
        {
            var repo = await repository.GetByIdAsync<Repository>(id);
            if (repo == null) return SyncResult.RepositoryNotFound();

            var prDtos = await githubGateway.GetPullRequestsAsync(repo.Owner, repo.Name);

            foreach (var prDto in prDtos)
            {
                var author = await UpsertUserAsync(prDto.Author);
                await UpsertPullRequestAsync(prDto, repo.Id, author.Id);

                var reviewDtos = await githubGateway.GetPullRequestReviewAsync(repo.Owner, repo.Name, prDto.Number);
                foreach (var reviewDto in reviewDtos)
                {
                    if (reviewDto.Reviewer == null || reviewDto.State == ReviewState.Pending) continue;

                    var reviewer = await UpsertUserAsync(reviewDto.Reviewer);
                    await UpsertReviewAsync(reviewDto, prDto.Id, reviewer.Id);
                }
            }

            repo.LastSyncedAt = DateTimeOffset.UtcNow;
            await repository.SaveChangesAsync();
            return SyncResult.Completed(prDtos.Count);
        }

        private async Task UpsertReviewAsync(GitHubReviewDto reviewDto, long prDtoId, long reviewerId)
        {
            var review = await repository.GetByIdAsync<Review>(reviewDto.Id);

            if (review != null)
            {
                review.State = reviewDto.State;
                review.SubmittedAt = reviewDto.SubmittedAt;
                await repository.SaveChangesAsync();
                return;
            }

            var newReview = new Review()
            {
                Id = reviewDto.Id,
                SubmittedAt = reviewDto.SubmittedAt,
                State = reviewDto.State,
                PullRequestId = prDtoId,
                ReviewerId = reviewerId
            };

            await repository.AddAsync(newReview);
            await repository.SaveChangesAsync();
        }

        private async Task<User> UpsertUserAsync(GitHubUserDto user)
        {
            var author = await repository.GetByIdAsync<User>(user.Id);

            if (author != null) return author;

            var insertAuthor = new User()
            {
                Id = user.Id,
                Login = user.Login,
                IsTeamMember = true,
                Type = user.Type
            };

            await repository.AddAsync(insertAuthor);
            await repository.SaveChangesAsync();
            return insertAuthor;

        }

        private async Task UpsertPullRequestAsync(GitHubPullRequestDto prDto, long repoId, long authorId)
        {
            var pr = await repository.GetByIdAsync<PullRequest>(prDto.Id);

            if (pr != null)
            {
                pr.IsDraft = prDto.IsDraft;
                pr.State = prDto.State;
                pr.Title = prDto.Title;
                pr.UpdatedAt = prDto.UpdatedAt;
                pr.ClosedAt = prDto.ClosedAt;
                pr.MergedAt = prDto.MergedAt;
                pr.ReadyForReviewAt = prDto.IsDraft ? null : prDto.CreatedAt;
                await repository.SaveChangesAsync();
                return;
            }

            var newPr = new PullRequest()
            {
                Id = prDto.Id,
                Title = prDto.Title,
                IsDraft = prDto.IsDraft,
                AuthorId = authorId,
                RepositoryId = repoId,
                UpdatedAt = prDto.UpdatedAt,
                ClosedAt = prDto.ClosedAt,
                MergedAt = prDto.MergedAt,
                State = prDto.State,
                Number = prDto.Number,
                CreatedAt = prDto.CreatedAt,
                ReadyForReviewAt = prDto.IsDraft ? null : prDto.CreatedAt
            };

            await repository.AddAsync(newPr);
            await repository.SaveChangesAsync();
        }
    }
}
