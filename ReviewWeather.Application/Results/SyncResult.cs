namespace ReviewWeather.Application.Results;

public enum SyncStatus
{
    Completed,
    RepositoryNotFound,
    NotFoundOnGitHub
}

public record SyncResult(SyncStatus Status, int PullRequestsSynced)
{
    public static SyncResult Completed(int pullRequestsSynced) =>
        new(SyncStatus.Completed, pullRequestsSynced);

    public static SyncResult RepositoryNotFound() =>
        new(SyncStatus.RepositoryNotFound, 0);

    public static SyncResult NotFoundOnGitHub() =>
        new(SyncStatus.NotFoundOnGitHub, 0);
}
