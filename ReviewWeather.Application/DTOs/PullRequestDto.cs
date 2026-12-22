using ReviewWeather.Domain.Enums;

namespace ReviewWeather.Application.DTOs;

public record PullRequestDto(
    long Id,
    int Number,
    string Title,
    string Author,
    PullRequestState State,
    bool IsDraft,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ReadyForReviewAt,
    DateTimeOffset? MergedAt,
    DateTimeOffset? ClosedAt
);
