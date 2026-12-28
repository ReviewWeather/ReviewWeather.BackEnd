using Microsoft.EntityFrameworkCore;
using ReviewWeather.Application.DTOs;
using ReviewWeather.Application.Exceptions;
using ReviewWeather.Application.Results;
using ReviewWeather.Application.Services;
using ReviewWeather.Domain.Entities;
using ReviewWeather.Domain.Enums;
using ReviewWeather.Infrastructure;
using ReviewWeather.Infrastructure.Common;
using ReviewWeather.Tests.TestSupport;

namespace ReviewWeather.Tests;

public class RepositoryServiceTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeGitHubGateway gitHub = new()
    {
        Repository = new GitHubRepositoryDto(1, "team", "app")
    };

    [Fact]
    public async Task Add_NewRepository_SavesItAsTracked()
    {
        var database = await postgres.CreateDatabaseAsync();

        await using (var context = database.CreateContext())
        {
            var result = await CreateService(context).AddRepositoryAsync("team", "app");
            Assert.Equal(AddRepositoryStatus.Added, result.Status);
        }

        await using var assertContext = database.CreateContext();
        var repository = await assertContext.Repositories.SingleAsync();
        Assert.Equal(1, repository.Id);
        Assert.True(repository.IsTracked);
    }

    [Theory]
    [InlineData(true, AddRepositoryStatus.AlreadyTracked)]
    [InlineData(false, AddRepositoryStatus.Added)]
    public async Task Add_ExistingRepository_IsTrackedAfterwards(bool wasTracked, AddRepositoryStatus expected)
    {
        var database = await CreateDatabaseWithAsync(Repository(1, "team", "app", wasTracked));

        await using (var context = database.CreateContext())
        {
            var result = await CreateService(context).AddRepositoryAsync("team", "app");
            Assert.Equal(expected, result.Status);
        }

        await using var assertContext = database.CreateContext();
        Assert.True((await assertContext.Repositories.SingleAsync()).IsTracked);
    }

    [Fact]
    public async Task Add_WhenNotOnGitHub_SavesNothing()
    {
        var database = await postgres.CreateDatabaseAsync();
        gitHub.Repository = null;

        await using var context = database.CreateContext();
        var result = await CreateService(context).AddRepositoryAsync("team", "missing");

        Assert.Equal(AddRepositoryStatus.NotFoundOnGitHub, result.Status);
        Assert.Empty(await context.Repositories.ToListAsync());
    }

    [Fact]
    public async Task GetAll_ReturnsRepositoriesSortedByOwnerThenName()
    {
        var database = await CreateDatabaseWithAsync(
            Repository(1, "team", "web"), Repository(2, "team", "app"), Repository(3, "alpha", "zoo"));

        await using var context = database.CreateContext();
        var repositories = await CreateService(context).GetAllAsync();

        Assert.Equal(["alpha/zoo", "team/app", "team/web"], repositories.Select(r => $"{r.Owner}/{r.Name}"));
    }

    [Fact]
    public async Task GetPullRequests_ReturnsOnlyThatRepository_NewestFirst()
    {
        // Arrange
        var author = new User { Id = 10, Login = "author" };
        var database = await CreateDatabaseWithAsync(
            Repository(1, "team", "app"),
            Repository(2, "team", "other"),
            PullRequest(id: 100, repositoryId: 1, number: 1, author, CreatedAt),
            PullRequest(id: 101, repositoryId: 1, number: 2, author, CreatedAt.AddDays(1)),
            PullRequest(id: 200, repositoryId: 2, number: 1, author, CreatedAt));

        // Act
        await using var context = database.CreateContext();
        var pullRequests = await CreateService(context).GetPullRequestsAsync(1);

        // Assert
        Assert.NotNull(pullRequests);
        Assert.Equal([101, 100], pullRequests.Select(pr => pr.Id));
        Assert.All(pullRequests, pr => Assert.Equal("author", pr.Author));
    }

    [Fact]
    public async Task GetPullRequests_UnknownRepositoryIsNull_ButEmptyRepositoryIsAnEmptyList()
    {
        var database = await CreateDatabaseWithAsync(Repository(1, "team", "app"));

        await using var context = database.CreateContext();
        var service = CreateService(context);

        Assert.Null(await service.GetPullRequestsAsync(999));
        Assert.Empty((await service.GetPullRequestsAsync(1))!);
    }

    [Fact]
    public async Task GetWaitingPullRequests_UnknownRepositoryIsNull_ButEmptyRepositoryIsAnEmptyList()
    {
        var database = await CreateDatabaseWithAsync(Repository(1, "team", "app"));

        await using var context = database.CreateContext();
        var service = CreateService(context);

        Assert.Null(await service.GetWaitingPullRequestsAsync(999));
        Assert.Empty((await service.GetWaitingPullRequestsAsync(1))!);
    }

    [Fact]
    public async Task GetWaitingPullRequests_LeavesOutMergedAndClosedOnes()
    {
        var author = new User { Id = 10, Login = "author" };
        var open = PullRequest(id: 100, repositoryId: 1, number: 1, author, CreatedAt);
        var merged = PullRequest(id: 101, repositoryId: 1, number: 2, author, CreatedAt);
        var closed = PullRequest(id: 102, repositoryId: 1, number: 3, author, CreatedAt);
        merged.State = PullRequestState.Merged;
        closed.State = PullRequestState.Closed;
        var database = await CreateDatabaseWithAsync(Repository(1, "team", "app"), open, merged, closed);

        await using var context = database.CreateContext();
        var waiting = await CreateService(context).GetWaitingPullRequestsAsync(1);

        Assert.Equal([100], waiting!.Select(pr => pr.Id));
    }

    [Fact]
    public async Task GetWaitingPullRequests_LeavesOutDrafts()
    {
        var draft = PullRequest(id: 100, repositoryId: 1, number: 1, new User { Id = 10, Login = "author" }, CreatedAt);
        draft.IsDraft = true;
        var database = await CreateDatabaseWithAsync(Repository(1, "team", "app"), draft);

        await using var context = database.CreateContext();

        Assert.Empty((await CreateService(context).GetWaitingPullRequestsAsync(1))!);
    }

    [Theory]
    [InlineData(null, true)]        // nobody reviewed it
    [InlineData("colleague", false)]
    [InlineData("author", true)]    // your own comments are not a review
    [InlineData("bot", true)]       // a person still has to look at it
    public async Task GetWaitingPullRequests_WaitsUntilAnotherPersonReviews(string? reviewer, bool expected)
    {
        var author = new User { Id = 10, Login = "author" };
        var pullRequest = PullRequest(id: 100, repositoryId: 1, number: 1, author, CreatedAt);

        if (reviewer != null)
        {
            pullRequest.Reviews.Add(new Review
            {
                Id = 500,
                State = ReviewState.Commented,
                SubmittedAt = CreatedAt.AddHours(1),
                Reviewer = reviewer switch
                {
                    "author" => author,
                    "bot" => new User { Id = 11, Login = "bot", Type = UserType.Bot },
                    _ => new User { Id = 12, Login = reviewer }
                }
            });
        }

        var database = await CreateDatabaseWithAsync(Repository(1, "team", "app"), pullRequest);

        await using var context = database.CreateContext();
        var waiting = await CreateService(context).GetWaitingPullRequestsAsync(1);

        Assert.Equal(expected, waiting!.Any());
    }

    [Fact]
    public async Task GetWaitingPullRequests_ReturnsOnlyThatRepository_OldestFirst()
    {
        var author = new User { Id = 10, Login = "author" };
        var database = await CreateDatabaseWithAsync(
            Repository(1, "team", "app"),
            Repository(2, "team", "other"),
            PullRequest(id: 100, repositoryId: 1, number: 1, author, CreatedAt.AddDays(1)),
            PullRequest(id: 101, repositoryId: 1, number: 2, author, CreatedAt),
            PullRequest(id: 200, repositoryId: 2, number: 1, author, CreatedAt));

        await using var context = database.CreateContext();
        var waiting = await CreateService(context).GetWaitingPullRequestsAsync(1);

        Assert.Equal([101, 100], waiting!.Select(pr => pr.Id));
    }

    [Fact]
    public async Task Save_WhenAnotherRequestSavedTheSameRow_ThrowsDataConflict()
    {
        var database = await postgres.CreateDatabaseAsync();
        await using var firstRequest = database.CreateContext();
        await using var secondRequest = database.CreateContext();
        firstRequest.Add(Repository(1, "team", "app"));
        secondRequest.Add(Repository(1, "team", "app"));

        await new EfRepository(firstRequest).SaveChangesAsync();

        await Assert.ThrowsAsync<DataConflictException>(() => new EfRepository(secondRequest).SaveChangesAsync());
    }

    // ---- Helpers ----

    private RepositoryService CreateService(ReviewWeatherDbContext context) =>
        new(gitHub, new EfRepository(context));

    private async Task<TestDatabase> CreateDatabaseWithAsync(params object[] entities)
    {
        var database = await postgres.CreateDatabaseAsync();

        await using var context = database.CreateContext();
        context.AddRange(entities);
        await context.SaveChangesAsync();

        return database;
    }

    private static Repository Repository(long id, string owner, string name, bool isTracked = true) =>
        new() { Id = id, Owner = owner, Name = name, IsTracked = isTracked };

    private static PullRequest PullRequest(
        long id, long repositoryId, int number, User author, DateTimeOffset createdAt) =>
        new()
        {
            Id = id,
            RepositoryId = repositoryId,
            Number = number,
            Title = $"Pull request {number}",
            Author = author,
            State = PullRequestState.Open,
            CreatedAt = createdAt,
            UpdatedAt = createdAt
        };
}
