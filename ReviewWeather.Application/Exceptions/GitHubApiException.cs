namespace ReviewWeather.Application.Exceptions;

public enum GitHubError
{
    RateLimited,
    AccessDenied,
    Unavailable
}

/// <summary>
/// A call to GitHub failed. The gateway throws this instead of Octokit's own exceptions,
/// so the other layers don't need to know that Octokit exists.
/// </summary>
public class GitHubApiException(GitHubError error, Exception innerException, TimeSpan? retryAfter = null)
    : Exception($"GitHub request failed: {error}.", innerException)
{
    public GitHubError Error { get; } = error;

    public TimeSpan? RetryAfter { get; } = retryAfter;
}
