using Microsoft.AspNetCore.Mvc;

using Weather.Api.Models;
using Weather.Api.Services;

namespace Weather.Api.Controllers;

/// <summary>
/// Exposes the aggregated historical weather lookup over HTTP.
/// </summary>
/// <param name="weatherService">Orchestrates parsing, caching, and fetching.</param>
/// <param name="logger">Logger for request-level failures.</param>
[ApiController]
[Route("api/weather")]
public sealed class WeatherController(
    WeatherService weatherService,
    ILogger<WeatherController> logger) : ControllerBase
{
    /// <summary>
    /// Returns one entry per unique valid date in the dates file, plus the
    /// invalid input lines. A date that fails upstream is reported inside
    /// its entry; only an unreadable dates file fails the whole request.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The aggregated weather response.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(WeatherResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<WeatherResponse>> GetWeatherAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await weatherService.GetWeatherAsync(cancellationToken);
            return Ok(response);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.DatesFileReadFailed(ex);

            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Weather data unavailable",
                detail: "The dates input file could not be read.");
        }
    }
}