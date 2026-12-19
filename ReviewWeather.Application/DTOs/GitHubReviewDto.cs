using ReviewWeather.Domain.Enums;

namespace ReviewWeather.Application.DTOs;

public record GitHubReviewDto(
    long Id,
    GitHubUserDto? Reviewer,
    ReviewState State,
    DateTimeOffset? SubmittedAt
);
