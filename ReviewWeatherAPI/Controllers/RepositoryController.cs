using Microsoft.AspNetCore.Mvc;
using ReviewWeather.Application.DTOs;
using ReviewWeather.Application.Interfaces;
using ReviewWeather.Application.Requests;
using ReviewWeather.Application.Results;

namespace ReviewWeatherAPI.Controllers
{
    [ApiController]
    [Route("api/repositories")]
    public class RepositoryController(IRepositoryService repositoryService, ISyncService syncService) : ControllerBase
    {
        private readonly IRepositoryService repositoryService = repositoryService;
        private readonly ISyncService syncService = syncService;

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
        public IActionResult GetAll()
        {
            var repositories = repositoryService.GetAllAsync();

            return Ok(repositories);
        }

        [HttpPost("{id:long}")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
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
               _ => throw new InvalidOperationException($"Unhandled status {result.Status}")
           };
        }

        [HttpGet("{id:long}/pull-requests")]
        [ProducesResponseType<IReadOnlyList<PullRequestDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetPullRequests(long id)
        {
            var pullRequests = await repositoryService.GetPullRequestsAsync(id);

            return pullRequests == null ? NotFound() : Ok(pullRequests);
        }
    }
}
