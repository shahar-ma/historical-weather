using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Weather.Api.Models;

namespace Weather.Api.Services;

/// <summary>
/// Orchestrates one weather request: read the dates file, parse each line,
/// serve valid dates from cache when possible, fetch the rest from
/// Open-Meteo sequentially, and aggregate entries plus invalid inputs.
/// </summary>
/// <param name="reader">Reads non-empty lines from the dates file.</param>
/// <param name="client">Typed Open-Meteo client.</param>
/// <param name="cache">Per-date JSON cache.</param>
/// <param name="options">Location and timezone configuration.</param>
/// <param name="datesFilePath">Absolute path of the dates input file.</param>
/// <param name="logger">Logger for per-date fetch outcomes.</param>
public sealed class WeatherService(
    DateFileReader reader,
    OpenMeteoClient client,
    WeatherCache cache,
    IOptions<WeatherOptions> options,
    string datesFilePath,
    ILogger<WeatherService> logger)
{
    private const string OkStatus = "ok";
    private const string NoDataStatus = "no-data";
    private const string ErrorStatus = "error";

    private readonly WeatherOptions _options = options.Value;

    private readonly string _datesFilePath = string.IsNullOrWhiteSpace(datesFilePath)
        ? throw new ArgumentException("Dates file path must not be empty.", nameof(datesFilePath))
        : datesFilePath;

    /// <summary>
    /// Builds the aggregated weather response for the configured dates file.
    /// A missing or unreadable dates file throws, because there is no
    /// sensible partial response without input; per-date upstream failures
    /// are reported inside their entries instead.
    /// </summary>
    /// <param name="cancellationToken">Cancels the whole operation.</param>
    /// <returns>Entries for valid dates plus the invalid input lines.</returns>
    public async Task<WeatherResponse> GetWeatherAsync(
        CancellationToken cancellationToken = default)
    {
        var lines = await reader.ReadNonEmptyLinesAsync(_datesFilePath, cancellationToken);

        var entries = new List<WeatherEntry>();
        var invalidInputs = new List<InvalidDateEntry>();
        var seenDates = new HashSet<DateOnly>();

        foreach (var rawInput in lines)
        {
            var result = DateParser.Parse(rawInput);

            if (!result.IsValid || result.Date is null)
            {
                invalidInputs.Add(new InvalidDateEntry(
                    rawInput,
                    result.ErrorReason ?? "Date could not be parsed."));
                continue;
            }

            if (!seenDates.Add(result.Date.Value))
            {
                continue;
            }

            entries.Add(await GetEntryAsync(result.Date.Value, cancellationToken));
        }

        return new WeatherResponse(
            _options.LocationName,
            _options.Timezone,
            entries,
            invalidInputs);
    }

    private async Task<WeatherEntry> GetEntryAsync(
        DateOnly date,
        CancellationToken cancellationToken)
    {
        var isoDate = FormatDate(date);

        var cached = await cache.TryGetAsync(date, cancellationToken);
        if (cached is not null)
        {
            logger.WeatherServedFromCache(isoDate);
            return MapPayload(date, cached);
        }

        try
        {
            var fetch = await client.GetDailyWeatherAsync(date, cancellationToken);
            var entry = MapPayload(date, fetch.Response);

            if (entry.Status == OkStatus)
            {
                await cache.SaveAsync(date, fetch, cancellationToken);
            }

            logger.WeatherFetchedFromOpenMeteo(isoDate);
            return entry;
        }
        catch (OpenMeteoException ex)
        {
            logger.OpenMeteoRequestFailed(ex, isoDate);
            return ErrorEntry(date, $"Open-Meteo returned HTTP {(int)ex.StatusCode}.");
        }
        catch (HttpRequestException ex)
        {
            logger.OpenMeteoUnreachable(ex, isoDate);
            return ErrorEntry(date, "Could not reach Open-Meteo.");
        }
        catch (JsonException ex)
        {
            logger.OpenMeteoResponseUnreadable(ex, isoDate);
            return ErrorEntry(date, "Open-Meteo returned an unreadable response.");
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.OpenMeteoRequestTimedOut(ex, isoDate);
            return ErrorEntry(date, "Open-Meteo request timed out.");
        }
    }

    private static WeatherEntry MapPayload(DateOnly date, OpenMeteoResponse payload)
    {
        var isoDate = FormatDate(date);
        var daily = payload.Daily;

        if (daily?.Time is null)
        {
            return NoDataEntry(date);
        }

        var index = -1;
        for (var i = 0; i < daily.Time.Count; i++)
        {
            if (string.Equals(daily.Time[i], isoDate, StringComparison.Ordinal))
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            return NoDataEntry(date);
        }

        var minTemperatureF = ValueAt(daily.Temperature2mMin, index);
        var maxTemperatureF = ValueAt(daily.Temperature2mMax, index);
        var precipitationInches = ValueAt(daily.PrecipitationSum, index);

        var isComplete =
            minTemperatureF is not null &&
            maxTemperatureF is not null &&
            precipitationInches is not null;

        return new WeatherEntry(
            isoDate,
            minTemperatureF,
            maxTemperatureF,
            precipitationInches,
            isComplete ? OkStatus : NoDataStatus,
            isComplete ? null : "Open-Meteo returned incomplete data for this date.");
    }

    private static double? ValueAt(List<double?>? values, int index) =>
        values is not null && index < values.Count ? values[index] : null;

    private static WeatherEntry NoDataEntry(DateOnly date) =>
        new(
            FormatDate(date),
            null,
            null,
            null,
            NoDataStatus,
            "Open-Meteo returned no data for this date.");

    private static WeatherEntry ErrorEntry(DateOnly date, string message) =>
        new(FormatDate(date), null, null, null, ErrorStatus, message);

    private static string FormatDate(DateOnly date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}