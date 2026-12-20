namespace ReviewWeather.Application.DTOs;

public record RepositoryDto(
    long Id,
    string Owner,
    string Name,
    bool IsTracked,
    DateTimeOffset? LastSyncedAt
);
