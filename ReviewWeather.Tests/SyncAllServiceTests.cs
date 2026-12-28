using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReviewWeather.Application;
using ReviewWeather.Application.DTOs;
using ReviewWeather.Application.Exceptions;
using ReviewWeather.Application.Interfaces;
using ReviewWeather.Application.Results;
using ReviewWeather.Domain.Entities;
using ReviewWeather.Domain.Enums;
using ReviewWeather.Infrastructure.Common;
using ReviewWeather.Tests.TestSupport;

namespace ReviewWeather.Tests;

public class SyncAllServiceTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private readonly FakeGitHub gitHub = new();

    [Fact]
    public async Task SyncAll_SyncsOnlyTrackedRepositories()
    {
        var database = await CreateDatabaseWithAsync(Repository(1), Repository(2, isTracked: false), Repository(3));

        var result = await SyncAllAsync(database);

        Assert.Equal(new SyncAllResult(Succeeded: 2, Failed: 0), result);
        Assert.Equal(["repo-1", "repo-3"], gitHub.RequestedRepositories);
    }

    [Fact]
    public async Task SyncAll_WhenOneFailsHalfway_SavesNothingOfIt_AndSyncsTheOthers()
    {
        var database = await CreateDatabaseWithAsync(Repository(1), Repository(2));
        gitHub.ReviewErrors["repo-1"] = new GitHubApiException(GitHubError.Unavailable, new Exception());

        var result = await SyncAllAsync(database);

        Assert.Equal(new SyncAllResult(Succeeded: 1, Failed: 1), result);

        await using var context = database.CreateContext();
        Assert.Equal([2L], await context.PullRequests.Select(pr => pr.RepositoryId).ToListAsync());
        Assert.Null((await context.Repositories.SingleAsync(r => r.Id == 1)).LastSyncedAt);
    }

    [Fact]
    public async Task SyncAll_WhenRateLimited_StopsAndCountsTheRestAsFailed()
    {
        var database = await CreateDatabaseWithAsync(Repository(1), Repository(2), Repository(3));
        gitHub.ReviewErrors["repo-2"] = new GitHubApiException(GitHubError.RateLimited, new Exception());

        var result = await SyncAllAsync(database);

        Assert.Equal(new SyncAllResult(Succeeded: 1, Failed: 2), result);
        Assert.Equal(["repo-1", "repo-2"], gitHub.RequestedRepositories);
    }

    [Fact]
    public async Task SyncAll_WhenRepositoryWasDeletedOnGitHub_CountsItAsFailed()
    {
        var database = await CreateDatabaseWithAsync(Repository(1), Repository(2));
        gitHub.DeletedRepositories.Add("repo-1");

        Assert.Equal(new SyncAllResult(Succeeded: 1, Failed: 1), await SyncAllAsync(database));
    }

    [Fact]
    public async Task SyncAll_WithoutRepositories_DoesNothing()
    {
        var database = await postgres.CreateDatabaseAsync();

        Assert.Equal(new SyncAllResult(Succeeded: 0, Failed: 0), await SyncAllAsync(database));
    }

    // ---- Helpers ----

    /// <summary>Uses the app's own service registrations, so every scope gets its own DbContext like in production.</summary>
    private async Task<SyncAllResult> SyncAllAsync(TestDatabase database)
    {
        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddApplication()
            .AddScoped(_ => database.CreateContext())
            .AddScoped<IRepository, EfRepository>()
            .AddSingleton<IGitHubGateway>(gitHub)
            .BuildServiceProvider(validateScopes: true);

        await using var scope = provider.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<ISyncAllService>().SyncAllAsync();
    }

    private async Task<TestDatabase> CreateDatabaseWithAsync(params Repository[] repositories)
    {
        var database = await postgres.CreateDatabaseAsync();

        await using var context = database.CreateContext();
        context.AddRange(repositories);
        await context.SaveChangesAsync();

        return database;
    }

    private static Repository Repository(long id, bool isTracked = true) =>
        new() { Id = id, Owner = "team", Name = $"repo-{id}", IsTracked = isTracked };

    /// <summary>Knows every repository called "repo-{id}". Each one has a single pull request.</summary>
    private class FakeGitHub : IGitHubGateway
    {
        private static readonly GitHubUserDto Author = new(Id: 10, Login: "author", UserType.User);

        public List<string> RequestedRepositories { get; } = [];

        public HashSet<string> DeletedRepositories { get; } = [];

        /// <summary>Repository name → the error it gives while its reviews are loading.</summary>
        public Dictionary<string, Exception> ReviewErrors { get; } = [];

        public Task<GitHubRepositoryDto?> GetRepositoryAsync(string owner, string repo)
        {
            RequestedRepositories.Add(repo);

            return Task.FromResult(DeletedRepositories.Contains(repo)
                ? null
                : new GitHubRepositoryDto(IdOf(repo), owner, repo));
        }

        public Task<IReadOnlyList<GitHubPullRequestDto>> GetPullRequestsAsync(string owner, string repo)
        {
            var createdAt = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

            return Task.FromResult<IReadOnlyList<GitHubPullRequestDto>>(
            [
                new(Id: IdOf(repo) * 100, Number: 1, "Pull request 1", Author, PullRequestState.Open, IsDraft: false,
                    createdAt, UpdatedAt: createdAt, ClosedAt: null, MergedAt: null)
            ]);
        }

        public Task<IReadOnlyList<GitHubReviewDto>> GetPullRequestReviewsAsync(string owner, string repo, int number) =>
            ReviewErrors.TryGetValue(repo, out var error)
                ? Task.FromException<IReadOnlyList<GitHubReviewDto>>(error)
                : Task.FromResult<IReadOnlyList<GitHubReviewDto>>([]);

        public Task<IReadOnlyList<GitHubRepositoryDto>> GetAllRepositoriesAsync() =>
            throw new NotSupportedException();

        private static long IdOf(string repo) => long.Parse(repo["repo-".Length..]);
    }
}
