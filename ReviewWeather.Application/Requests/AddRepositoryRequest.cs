using System.ComponentModel.DataAnnotations;

namespace ReviewWeather.Application.Requests;

// The JSON body of POST /api/repositories, e.g. { "owner": "danislav", "name": "test" }.
// [Required] + [ApiController] = an automatic 400 Bad Request if a field is missing or empty,
// before the action method even runs.
public record AddRepositoryRequest(
    [Required] string Owner,
    [Required] string Name
);
