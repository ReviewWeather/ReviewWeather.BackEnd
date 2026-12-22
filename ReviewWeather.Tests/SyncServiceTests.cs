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
    private static readonly GitHubUserDto Reviewer = new(Id: 20, Login: "reviewer", UserType.User);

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

    [Fact]
    public async Task Sync_WhenRunTwice_DoesNotCreateDuplicate()
    {
        //Arrange 
        var database = await CreateDatabaseWithRepositoryAsync();
        gitHub.PullRequests.Add(PullRequest(id:100, number:1));

        //Act
        await SyncAsync(database);
        await SyncAsync(database);

        //Assert
        await using var contest = database.CreateContext();
        Assert.Equal(1, await contest.PullRequests.CountAsync());   
    }

    [Fact]
    public async Task Sync_WhenPullRequestWasMerged_UpdatesItsState()
    {
        //Arrange 
        var database = await CreateDatabaseWithRepositoryAsync();
        gitHub.PullRequests.Add(PullRequest(id: 100, number: 1));

        //Act
        await SyncAsync(database);
        gitHub.PullRequests.Clear();
        gitHub.PullRequests.Add(PullRequest(id: 100, number: 1, PullRequestState.Merged));

        await SyncAsync(database);

        //Assert
        await using var context = database.CreateContext();
        Assert.Equal(PullRequestState.Merged, context.PullRequests.First(pr => pr.Id == 100).State);
    }

    [Fact]
    public async Task Sync_SavesSubmittedReviews_AndSkipsPendingOnes()
    {
        // Arrange
        var database = await CreateDatabaseWithRepositoryAsync();
        gitHub.PullRequests.Add(PullRequest(id: 100, number: 1));
        gitHub.Reviews[1] =
        [
            new GitHubReviewDto(500, Reviewer, ReviewState.Approved, SubmittedAt: CreatedAt.AddHours(2)),
            new GitHubReviewDto(501, Reviewer, ReviewState.Pending, SubmittedAt: null)
        ];

        // Act
        await SyncAsync(database);

        // Assert
        await using var context = database.CreateContext();
        var review = await context.Reviews.Include(r => r.Reviewer).SingleAsync();
        Assert.Equal(500, review.Id);
        Assert.Equal(100, review.PullRequestId);
        Assert.Equal("reviewer", review.Reviewer.Login);
        Assert.Equal(ReviewState.Approved, review.State);
        Assert.Equal(CreatedAt.AddHours(2), review.SubmittedAt);
    }

    [Fact]
    public async Task Sync_WhenReviewWasDismissed_UpdatesItsState()
    {
        // Arrange
        var database = await CreateDatabaseWithRepositoryAsync();
        gitHub.PullRequests.Add(PullRequest(id: 100, number: 1));
        gitHub.Reviews[1] = [new GitHubReviewDto(500, Reviewer, ReviewState.Approved, CreatedAt)];
        await SyncAsync(database);

        // Act
        gitHub.Reviews[1] = [new GitHubReviewDto(500, Reviewer, ReviewState.Dismissed, CreatedAt)];
        await SyncAsync(database);

        // Assert
        await using var context = database.CreateContext();
        Assert.Equal(ReviewState.Dismissed, (await context.Reviews.SingleAsync()).State);
    }

    [Fact]
    public async Task Sync_WhenPullRequestIsDraft_IsNotReadyForReview()
    {
        // Arrange
        var database = await CreateDatabaseWithRepositoryAsync();
        gitHub.PullRequests.Add(PullRequest(id: 100, number: 1) with { IsDraft = true });
        gitHub.PullRequests.Add(PullRequest(id: 101, number: 2));

        // Act
        await SyncAsync(database);

        // Assert
        await using var context = database.CreateContext();
        Assert.Null((await context.PullRequests.SingleAsync(pr => pr.Number == 1)).ReadyForReviewAt);
        Assert.Equal(CreatedAt, (await context.PullRequests.SingleAsync(pr => pr.Number == 2)).ReadyForReviewAt);
    }

    [Theory]
    [InlineData(UserType.User, true)]
    [InlineData(UserType.Bot, false)]
    public async Task Sync_NewUser_IsTeamMemberOnlyWhenHuman(UserType type, bool expected)
    {
        // Arrange
        var database = await CreateDatabaseWithRepositoryAsync();
        gitHub.PullRequests.Add(PullRequest(id: 100, number: 1) with { Author = Author with { Type = type } });

        // Act
        await SyncAsync(database);

        // Assert
        await using var context = database.CreateContext();
        Assert.Equal(expected, (await context.Users.SingleAsync()).IsTeamMember);
    }

    [Fact]
    public async Task Sync_ExistingUser_UpdatesLoginButKeepsTeamMemberChoice()
    {
        // Arrange: someone marked the author as "not in the team"
        var database = await CreateDatabaseWithRepositoryAsync();
        gitHub.PullRequests.Add(PullRequest(id: 100, number: 1));
        await SyncAsync(database);

        await using (var context = database.CreateContext())
        {
            (await context.Users.SingleAsync()).IsTeamMember = false;
            await context.SaveChangesAsync();
        }

        // Act: the author renamed their GitHub account
        gitHub.PullRequests[0] = PullRequest(id: 100, number: 1) with { Author = Author with { Login = "new-login" } };
        await SyncAsync(database);

        // Assert
        await using var assertContext = database.CreateContext();
        var user = await assertContext.Users.SingleAsync();
        Assert.Equal("new-login", user.Login);
        Assert.False(user.IsTeamMember);
    }

    [Fact]
    public async Task Sync_WhenAnotherUserTakesAnOldLogin_SavesBothUsers()
    {
        // Arrange
        var database = await CreateDatabaseWithRepositoryAsync();
        gitHub.PullRequests.Add(PullRequest(id: 100, number: 1));
        await SyncAsync(database);

        // Act: a different account (other ID) now uses the login "author"
        gitHub.PullRequests.Clear();
        gitHub.PullRequests.Add(PullRequest(id: 101, number: 2) with { Author = Author with { Id = 99 } });
        await SyncAsync(database);

        // Assert
        await using var context = database.CreateContext();
        Assert.Equal(2, await context.Users.CountAsync(u => u.Login == "author"));
    }

    [Fact]
    public async Task Sync_WhenRepositoryWasRenamed_UpdatesOwnerAndName()
    {
        // Arrange
        var database = await CreateDatabaseWithRepositoryAsync();
        gitHub.Repository = new GitHubRepositoryDto(RepositoryId, "new-team", "new-app");

        // Act
        var result = await SyncAsync(database);

        // Assert
        Assert.Equal(SyncStatus.Completed, result.Status);

        await using var context = database.CreateContext();
        var repository = await context.Repositories.SingleAsync();
        Assert.Equal("new-team", repository.Owner);
        Assert.Equal("new-app", repository.Name);
        Assert.NotNull(repository.LastSyncedAt);
    }

    [Fact]
    public async Task Sync_WhenRepositoryIsNotInDatabase_ReturnsRepositoryNotFound()
    {
        var emptyDatabase = await postgres.CreateDatabaseAsync();

        var result = await SyncAsync(emptyDatabase);

        Assert.Equal(SyncStatus.RepositoryNotFound, result.Status);
    }

    [Fact]
    public async Task Sync_WhenRepositoryWasDeletedOnGitHub_ReturnsNotFoundOnGitHub()
    {
        var database = await CreateDatabaseWithRepositoryAsync();
        gitHub.Repository = null;

        var result = await SyncAsync(database);

        Assert.Equal(SyncStatus.NotFoundOnGitHub, result.Status);
    }

    [Fact]
    public async Task Sync_WhenNewRepositoryUsesTheOldName_DoesNotMixTheirData()
    {
        // Arrange: same owner and name, but a different ID
        var database = await CreateDatabaseWithRepositoryAsync();
        gitHub.Repository = new GitHubRepositoryDto(Id: 2, "team", "app");
        gitHub.PullRequests.Add(PullRequest(id: 100, number: 1));

        // Act
        var result = await SyncAsync(database);

        // Assert
        Assert.Equal(SyncStatus.NotFoundOnGitHub, result.Status);

        await using var context = database.CreateContext();
        Assert.Empty(await context.PullRequests.ToListAsync());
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
