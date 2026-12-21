using System.Globalization;
using System.Text.Json;

using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

using Weather.Api.Models;

namespace Weather.Api.Services;

/// <summary>
/// Typed HTTP client for the Open-Meteo historical weather archive.
/// </summary>
/// <remarks>
/// Initializes a new instance of <see cref="OpenMeteoClient"/>.
/// </remarks>
/// <param name="httpClient">Configured HTTP client instance.</param>
/// <param name="options">Endpoint, location, timezone, and unit options.</param>
/// <param name="logger">Logger for upstream request diagnostics.</param>
public sealed class OpenMeteoClient(
    HttpClient httpClient,
    IOptions<WeatherOptions> options,
    ILogger<OpenMeteoClient> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly WeatherOptions _options = options.Value;

    /// <summary>
    /// Fetches daily weather for a single date from Open-Meteo.
    /// </summary>
    /// <param name="date">Historical date to fetch.</param>
    /// <param name="cancellationToken">Token used to cancel the HTTP request.</param>
    /// <returns>
    /// The exact upstream JSON for caching, alongside the parsed payload.
    /// </returns>
    /// <exception cref="OpenMeteoException">
    /// Open-Meteo answered with a non-success HTTP status.
    /// </exception>
    /// <exception cref="HttpRequestException">
    /// The request failed at the network level.
    /// </exception>
    /// <exception cref="JsonException">
    /// The upstream body was not valid JSON for the expected shape.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// The caller cancelled the request.
    /// </exception>
    public async Task<OpenMeteoFetchResult> GetDailyWeatherAsync(
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var isoDate = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        var url = QueryHelpers.AddQueryString(
            _options.EndpointUrl,
            new Dictionary<string, string?>
            {
                ["latitude"] = _options.Latitude.ToString(CultureInfo.InvariantCulture),
                ["longitude"] = _options.Longitude.ToString(CultureInfo.InvariantCulture),
                ["start_date"] = isoDate,
                ["end_date"] = isoDate,
                ["daily"] = "temperature_2m_max,temperature_2m_min,precipitation_sum",
                ["timezone"] = _options.Timezone,
                ["temperature_unit"] = _options.TemperatureUnit,
                ["precipitation_unit"] = _options.PrecipitationUnit,
            });

        using var response = await httpClient.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning(
                "Open-Meteo returned HTTP {StatusCode} for {Date}.",
                (int)response.StatusCode,
                isoDate);
            throw new OpenMeteoException(response.StatusCode, date);
        }

        var rawJson = await response.Content.ReadAsStringAsync(cancellationToken);
        var payload = JsonSerializer.Deserialize<OpenMeteoResponse>(rawJson, JsonOptions)
            ?? throw new JsonException($"Open-Meteo returned an empty payload for {isoDate}.");

        return new OpenMeteoFetchResult(rawJson, payload);
    }
}