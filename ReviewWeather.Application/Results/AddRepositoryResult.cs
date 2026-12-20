using ReviewWeather.Application.DTOs;

namespace ReviewWeather.Application.Results;

public enum AddRepositoryStatus
{
    Added,             
    AlreadyTracked,     
    NotFoundOnGitHub    
}

public record AddRepositoryResult(AddRepositoryStatus Status, RepositoryDto? Repository)
{
    public static AddRepositoryResult Added(RepositoryDto repository) =>
        new(AddRepositoryStatus.Added, repository);

    public static AddRepositoryResult AlreadyTracked(RepositoryDto repository) =>
        new(AddRepositoryStatus.AlreadyTracked, repository);

    public static AddRepositoryResult NotFoundOnGitHub() =>
        new(AddRepositoryStatus.NotFoundOnGitHub, null);
}
