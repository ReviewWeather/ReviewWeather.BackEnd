using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ReviewWeather.Application.DTOs;
using ReviewWeather.Application.Exceptions;
using ReviewWeather.Application.Results;
using ReviewWeather.Application.Services;
using ReviewWeather.Domain.Entities;
using ReviewWeather.Domain.Enums;
using ReviewWeather.Infrastructure.Common;
using ReviewWeather.Tests.TestSupport;

namespace ReviewWeather.Tests;

public class SyncServiceTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private const long RepositoryId = 1;

    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly GitHubUserDto Author = new(Id: 10, Login: "author", UserType.User);

    private readonly FakeGitHubGateway gitHub = new()
    {
        Repository = new GitHubRepositoryDto(RepositoryId, "team", "app")
    };

    [Fact]
    public async Task Sync_WhenGitHubFailsHalfway_SavesNothing()
    {
        // Arrange: one pull request on GitHub, but loading its reviews fails
        var database = await CreateDatabaseWithRepositoryAsync();
        gitHub.PullRequests.Add(PullRequest(id: 100, number: 1));
        gitHub.ReviewsError = new GitHubApiException(GitHubError.RateLimited, new Exception());

        // Act
        var sync = () => SyncAsync(database);

        // Assert: the error is reported, and no half-finished data is left behind
        await Assert.ThrowsAsync<GitHubApiException>(sync);

        await using var context = database.CreateContext();
        Assert.Empty(await context.PullRequests.ToListAsync());
        Assert.Empty(await context.Users.ToListAsync());
        Assert.Null((await context.Repositories.SingleAsync()).LastSyncedAt);
    }

    // ---- Helpers ----

    private async Task<TestDatabase> CreateDatabaseWithRepositoryAsync()
    {
        var database = await postgres.CreateDatabaseAsync();

        await using var context = database.CreateContext();
        context.Repositories.Add(new Repository { Id = RepositoryId, Owner = "team", Name = "app", IsTracked = true });
        await context.SaveChangesAsync();

        return database;
    }

    /// <summary>Runs one sync with its own context, just like one HTTP request does.</summary>
    private async Task<SyncResult> SyncAsync(TestDatabase database)
    {
        await using var context = database.CreateContext();
        var service = new SyncService(new EfRepository(context), gitHub, NullLogger<SyncService>.Instance);

        return await service.SyncRepositoryAsync(RepositoryId);
    }

    private static GitHubPullRequestDto PullRequest(
        long id,
        int number,
        PullRequestState state = PullRequestState.Open) =>
        new(id, number, $"Pull request {number}", Author, state, IsDraft: false,
            CreatedAt, UpdatedAt: CreatedAt, ClosedAt: null, MergedAt: null);
}
