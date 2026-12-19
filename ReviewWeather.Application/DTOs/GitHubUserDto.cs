using ReviewWeather.Domain.Enums;

namespace ReviewWeather.Application.DTOs;

public record GitHubUserDto(
    long Id,
    string Login,
    UserType Type
);
