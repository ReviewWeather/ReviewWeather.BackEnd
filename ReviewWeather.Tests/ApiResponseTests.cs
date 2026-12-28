using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ReviewWeather.Application.Exceptions;
using ReviewWeather.Application.Interfaces;
using ReviewWeather.Application.Results;

namespace ReviewWeather.Tests;

/// <summary>
/// Starts the real API in memory and sends it HTTP requests. Only the sync service is fake,
/// so these tests need neither a database nor GitHub.
/// </summary>
public class ApiResponseTests
{
    public static TheoryData<Exception, HttpStatusCode> ExpectedErrors => new()
    {
        { new GitHubApiException(GitHubError.RateLimited, new Exception()), HttpStatusCode.ServiceUnavailable },
        { new GitHubApiException(GitHubError.AccessDenied, new Exception()), HttpStatusCode.BadGateway },
        { new GitHubApiException(GitHubError.Unavailable, new Exception()), HttpStatusCode.BadGateway },
        { new DataConflictException(new Exception()), HttpStatusCode.Conflict },
        { new InvalidOperationException("secret detail"), HttpStatusCode.InternalServerError }
    };

    [Theory]
    [MemberData(nameof(ExpectedErrors), DisableDiscoveryEnumeration = true)]
    public async Task Sync_WhenItThrows_ReturnsProblemDetails(Exception exception, HttpStatusCode expected)
    {
        await using var api = CreateApi(() => throw exception);

        var response = await api.CreateClient().PostAsync("/api/repositories/1", content: null);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("secret detail", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Sync_WhenRateLimited_SaysWhenToTryAgain()
    {
        await using var api = CreateApi(() =>
            throw new GitHubApiException(GitHubError.RateLimited, new Exception(), TimeSpan.FromMinutes(4.2)));

        var response = await api.CreateClient().PostAsync("/api/repositories/1", content: null);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.Equal("Try again in about 5 minute(s).", problem?.Detail);
    }

    [Theory]
    [InlineData(SyncStatus.Completed, HttpStatusCode.OK)]
    [InlineData(SyncStatus.RepositoryNotFound, HttpStatusCode.NotFound)]
    [InlineData(SyncStatus.NotFoundOnGitHub, HttpStatusCode.NotFound)]
    public async Task Sync_ReturnsTheRightStatusCode(SyncStatus status, HttpStatusCode expected)
    {
        await using var api = CreateApi(() => new SyncResult(status, 0));

        var response = await api.CreateClient().PostAsync("/api/repositories/1", content: null);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task SyncAll_ReturnsHowManyWorkedAndFailed()
    {
        var expected = new SyncAllResult(Succeeded: 2, Failed: 1);
        await using var api = CreateApi(() => throw new InvalidOperationException("The wrong endpoint was called."));
        await using var apiWithSyncAll = api.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddScoped<ISyncAllService>(_ => new FakeSyncAllService(expected))));

        var response = await apiWithSyncAll.CreateClient().PostAsync("/api/repositories/sync", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expected, await response.Content.ReadFromJsonAsync<SyncAllResult>());
    }

    [Theory]
    [InlineData("", "app")]
    [InlineData("   ", "app")]
    [InlineData("a/b", "app")]
    [InlineData("team", "my app")]
    public async Task Add_WithInvalidName_ReturnsBadRequest(string owner, string name)
    {
        await using var api = CreateApi(() => SyncResult.Completed(0));

        var response = await api.CreateClient().PostAsJsonAsync("/api/repositories/add", new { owner, name });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---- Helpers ----

    private static WebApplicationFactory<Program> CreateApi(Func<SyncResult> sync) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");

            // The app doesn't start without these settings, but nothing connects to them here.
            builder.UseSetting("ConnectionStrings:defaultConnection", "Host=not-used");
            builder.UseSetting("GitHub:Token", "not-used");

            builder.ConfigureTestServices(services =>
                services.AddScoped<ISyncService>(_ => new FakeSyncService(sync)));
        });

    private class FakeSyncService(Func<SyncResult> sync) : ISyncService
    {
        public Task<SyncResult> SyncRepositoryAsync(long id) => Task.FromResult(sync());
    }

    private class FakeSyncAllService(SyncAllResult result) : ISyncAllService
    {
        public Task<SyncAllResult> SyncAllAsync() => Task.FromResult(result);
    }
}
