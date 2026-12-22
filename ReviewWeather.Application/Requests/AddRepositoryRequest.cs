using System.ComponentModel.DataAnnotations;

namespace ReviewWeather.Application.Requests;

// The JSON body of POST /api/repositories/add, e.g. { "owner": "danislav", "name": "test" }.
// The attributes + [ApiController] = an automatic 400 Bad Request if a value is missing or
// can't be a GitHub name, before the action method even runs.
public record AddRepositoryRequest(
    [Required]
    [StringLength(39)]
    [RegularExpression("[A-Za-z0-9_-]+", ErrorMessage = "The owner can only contain letters, digits, '-' and '_'.")]
    string Owner,

    [Required]
    [StringLength(100)]
    [RegularExpression("[A-Za-z0-9._-]+", ErrorMessage = "The name can only contain letters, digits, '.', '-' and '_'.")]
    string Name
);
