using ReviewWeather.Domain.Enums;

namespace ReviewWeather.Application.DTOs;

public record GitHubPullRequestDto(
    long Id,
    int Number,
    string Title,
    GitHubUserDto Author,
    PullRequestState State,
    bool IsDraft,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ClosedAt,
    DateTimeOffset? MergedAt
);
