namespace ReviewWeather.Application.Results;

public enum SyncStatus
{
    Completed,
    RepositoryNotFound
}

public record SyncResult(SyncStatus Status, int PullRequestsSynced)
{
    public static SyncResult Completed(int pullRequestsSynced) =>
        new(SyncStatus.Completed, pullRequestsSynced);

    public static SyncResult RepositoryNotFound() =>
        new(SyncStatus.RepositoryNotFound, 0);
}