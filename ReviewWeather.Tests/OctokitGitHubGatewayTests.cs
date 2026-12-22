using System.Net;
using Octokit;
using Octokit.Internal;
using ReviewWeather.Application.Exceptions;
using ReviewWeather.Domain.Enums;
using ReviewWeather.Infrastructure.GitHubAPI;
using ReviewWeather.Tests.TestSupport;

namespace ReviewWeather.Tests;

/// <summary>Checks how GitHub's answers and errors are translated. These tests need no database.</summary>
public class OctokitGitHubGatewayTests
{
    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "Bad credentials", GitHubError.AccessDenied)]
    [InlineData(HttpStatusCode.Forbidden, "Resource not accessible", GitHubError.AccessDenied)]
    [InlineData(HttpStatusCode.Forbidden, "You have exceeded a secondary rate limit", GitHubError.RateLimited)]
    [InlineData(HttpStatusCode.InternalServerError, "Server error", GitHubError.Unavailable)]
    public async Task ErrorFromGitHub_BecomesGitHubApiException(
        HttpStatusCode status, string message, GitHubError expected)
    {
        var gateway = CreateGateway(() => FakeHttpHandler.Json(status, $$"""{ "message": "{{message}}" }"""));

        var exception = await Assert.ThrowsAsync<GitHubApiException>(() => gateway.GetPullRequestsAsync("team", "app"));

        Assert.Equal(expected, exception.Error);
    }

    [Fact]
    public async Task RequestLimitReached_TellsWhenToRetry()
    {
        var gateway = CreateGateway(() =>
        {
            var response = FakeHttpHandler.Json(HttpStatusCode.Forbidden, """{ "message": "API rate limit exceeded" }""");
            response.Headers.Add("X-RateLimit-Limit", "5000");
            response.Headers.Add("X-RateLimit-Remaining", "0");
            response.Headers.Add("X-RateLimit-Reset", $"{DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds()}");
            return response;
        });

        var exception = await Assert.ThrowsAsync<GitHubApiException>(() => gateway.GetPullRequestsAsync("team", "app"));

        Assert.Equal(GitHubError.RateLimited, exception.Error);
        Assert.NotNull(exception.RetryAfter);
    }

    [Fact]
    public async Task NoConnection_BecomesUnavailable()
    {
        var gateway = CreateGateway(() => throw new HttpRequestException("No connection"));

        var exception = await Assert.ThrowsAsync<GitHubApiException>(() => gateway.GetRepositoryAsync("team", "app"));

        Assert.Equal(GitHubError.Unavailable, exception.Error);
    }

    [Fact]
    public async Task MissingRepository_IsNull()
    {
        var gateway = CreateGateway(() => FakeHttpHandler.Json(HttpStatusCode.NotFound, """{ "message": "Not Found" }"""));

        Assert.Null(await gateway.GetRepositoryAsync("team", "missing"));
    }

    [Fact]
    public async Task MergedPullRequestOfDeletedAccount_IsMergedByGhost()
    {
        // GitHub says "closed" for merged pull requests, and sends no user for deleted accounts
        var gateway = CreateGateway(() => FakeHttpHandler.Json(HttpStatusCode.OK, """
            [{
                "id": 100, "number": 1, "title": "Old work", "state": "closed", "draft": false, "user": null,
                "created_at": "2026-12-01T10:00:00Z", "updated_at": "2026-12-02T10:00:00Z",
                "closed_at": "2026-12-02T10:00:00Z", "merged_at": "2026-12-02T10:00:00Z"
            }]
            """));

        var pullRequest = Assert.Single(await gateway.GetPullRequestsAsync("team", "app"));

        Assert.Equal(PullRequestState.Merged, pullRequest.State);
        Assert.Equal("ghost", pullRequest.Author.Login);
    }

    private static OctokitGitHubGateway CreateGateway(Func<HttpResponseMessage> respond)
    {
        var httpClient = new HttpClientAdapter(() => new FakeHttpHandler(respond));
        var connection = new Connection(new ProductHeaderValue("ReviewWeather.Tests"), httpClient);

        return new OctokitGitHubGateway(new GitHubClient(connection));
    }
}
