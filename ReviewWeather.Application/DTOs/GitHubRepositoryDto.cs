namespace ReviewWeather.Application.DTOs;

public record GitHubRepositoryDto(
    long Id,
    string Owner,
    string Name
);
