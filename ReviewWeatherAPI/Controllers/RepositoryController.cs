using Microsoft.AspNetCore.Mvc;
using ReviewWeather.Application.DTOs;
using ReviewWeather.Application.Interfaces;
using ReviewWeather.Application.Requests;
using ReviewWeather.Application.Results;

namespace ReviewWeatherAPI.Controllers
{
    [ApiController]
    [Route("api/repositories")]
    public class RepositoryController(
        IRepositoryService repositoryService,
        ISyncService syncService,
        ISyncAllService syncAllService) : ControllerBase
    {
        [HttpPost("add")]
        [ProducesResponseType<RepositoryDto>(StatusCodes.Status201Created)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Add([FromBody] AddRepositoryRequest request)
        {
            var result = await repositoryService.AddRepositoryAsync(request.Owner, request.Name);

            return result.Status switch
            {
                AddRepositoryStatus.Added =>
                    CreatedAtAction(nameof(GetById), new { id = result.Repository!.Id }, result.Repository),

                AddRepositoryStatus.AlreadyTracked =>
                    Problem(
                        statusCode: StatusCodes.Status409Conflict,
                        title: "Repository is already tracked.",
                        detail: $"{result.Repository!.Owner}/{result.Repository.Name} has id {result.Repository.Id}."),

                AddRepositoryStatus.NotFoundOnGitHub =>
                    Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Repository not found on GitHub.",
                        detail: $"{request.Owner}/{request.Name} does not exist, or the token cannot access it."),

                _ => throw new InvalidOperationException($"Unhandled status: {result.Status}")
            };
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType<RepositoryDto>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(long id)
        {
            var repository = await repositoryService.GetByIdAsync(id);

            return repository == null ? NotFound() : Ok(repository);
        }

        [HttpGet]
        [ProducesResponseType<IReadOnlyList<RepositoryDto>>(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll()
        {
            return Ok(await repositoryService.GetAllAsync());
        }

        [HttpPost("{id:long}")]
        [ProducesResponseType<SyncResult>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
        public async Task<IActionResult> Sync(long id)
        {
            var result = await syncService.SyncRepositoryAsync(id);

            return result.Status switch
            {
                SyncStatus.Completed => Ok(result),

                SyncStatus.RepositoryNotFound =>
                    Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Repository is not in the database."),

                SyncStatus.NotFoundOnGitHub =>
                    Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Repository not found on GitHub.",
                        detail: "It was deleted, or the token can no longer access it."),

                _ => throw new InvalidOperationException($"Unhandled status: {result.Status}")
            };
        }

        [HttpPost("sync")]
        [ProducesResponseType<SyncAllResult>(StatusCodes.Status200OK)]
        public async Task<IActionResult> SyncAll()
        {
            return Ok(await syncAllService.SyncAllAsync());
        }

        [HttpGet("{id:long}/pull-requests")]
        [ProducesResponseType<IReadOnlyList<PullRequestDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetPullRequests(long id)
        {
            var pullRequests = await repositoryService.GetPullRequestsAsync(id);

            return pullRequests == null ? NotFound() : Ok(pullRequests);
        }

        [HttpGet("{id:long}/waiting-pull-requests")]
        [ProducesResponseType<IReadOnlyList<PullRequestDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetWaitingPullRequests(long id)
        {
            var waitingPRs = await repositoryService.GetWaitingPullRequestsAsync(id);
            return waitingPRs == null ? NotFound() : Ok(waitingPRs);
        }
    }
}
