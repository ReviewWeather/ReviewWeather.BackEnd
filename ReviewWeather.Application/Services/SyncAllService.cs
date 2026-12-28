using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ReviewWeather.Application.Exceptions;
using ReviewWeather.Application.Interfaces;
using ReviewWeather.Application.Results;
using ReviewWeather.Domain.Entities;

namespace ReviewWeather.Application.Services
{
    public class SyncAllService(
        IRepository repository,
        IServiceScopeFactory scopeFactory,
        ILogger<SyncAllService> logger) : ISyncAllService
    {
        public async Task<SyncAllResult> SyncAllAsync()
        {
            var repositoryIds = await repository.AllReadOnly<Repository>()
                .Where(r => r.IsTracked)
                .OrderBy(r => r.Id)
                .Select(r => r.Id)
                .ToListAsync();

            var succeeded = 0;

            foreach (var id in repositoryIds)
            {
                try
                {
                    var result = await SyncInOwnScopeAsync(id);

                    if (result.Status == SyncStatus.Completed)
                    {
                        succeeded++;
                    }
                    else
                    {
                        logger.LogWarning("Repository {RepositoryId} was not synced: {Status}", id, result.Status);
                    }
                }
                catch (GitHubApiException ex) when (ex.Error == GitHubError.RateLimited)
                {
                    logger.LogWarning(ex, "GitHub's request limit is reached, so the remaining repositories are skipped");
                    break;
                }
                catch (Exception ex)
                {
                    // One broken repository must not stop the others.
                    logger.LogError(ex, "Syncing repository {RepositoryId} failed", id);
                }
            }

            return new SyncAllResult(succeeded, Failed: repositoryIds.Count - succeeded);
        }

        /// <summary>
        /// Every repository gets its own DbContext. With a shared one, the unsaved changes of a failed sync
        /// would be saved together with the next repository.
        /// </summary>
        private async Task<SyncResult> SyncInOwnScopeAsync(long repositoryId)
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var syncService = scope.ServiceProvider.GetRequiredService<ISyncService>();

            return await syncService.SyncRepositoryAsync(repositoryId);
        }
    }
}
