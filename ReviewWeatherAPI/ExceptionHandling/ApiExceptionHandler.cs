using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ReviewWeather.Application.Exceptions;

namespace ReviewWeatherAPI.ExceptionHandling;

/// <summary>
/// Turns the exceptions we expect into clear ProblemDetails responses, in one place for all controllers.
/// Every other exception becomes a plain 500 without internal details.
/// </summary>
public class ApiExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problem = ToProblemDetails(exception);

        if (problem == null)
        {
            return false;
        }

        logger.LogWarning(exception, "Request failed with status {StatusCode}", problem.Status);

        httpContext.Response.StatusCode = problem.Status!.Value;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    private static ProblemDetails? ToProblemDetails(Exception exception) => exception switch
    {
        GitHubApiException { Error: GitHubError.RateLimited } ex => new ProblemDetails
        {
            Status = StatusCodes.Status503ServiceUnavailable,
            Title = "GitHub's request limit is reached.",
            Detail = ex.RetryAfter is { } wait
                ? $"Try again in about {Math.Max(1, (int)Math.Ceiling(wait.TotalMinutes))} minute(s)."
                : "Try again in a few minutes."
        },

        GitHubApiException { Error: GitHubError.AccessDenied } => new ProblemDetails
        {
            Status = StatusCodes.Status502BadGateway,
            Title = "GitHub refused the request.",
            Detail = "Check that the GitHub token is valid and can read this repository."
        },

        GitHubApiException => new ProblemDetails
        {
            Status = StatusCodes.Status502BadGateway,
            Title = "GitHub is not responding correctly.",
            Detail = "Try again in a few minutes."
        },

        DataConflictException => new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "This data was just saved by another request.",
            Detail = "Refresh the page and try again."
        },

        _ => null
    };
}
