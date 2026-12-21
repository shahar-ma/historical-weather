using System.Globalization;
using System.Text.Json;
using Weather.Api.Models;

namespace Weather.Api.Services;

/// <summary>
/// Stores Open-Meteo responses as one JSON file per date so repeat
/// requests do not call the upstream API again.
/// </summary>
/// <param name="cacheDirectory">Absolute path of the cache folder.</param>
/// <param name="logger">Logger for cache read and write problems.</param>
public sealed class WeatherCache(string cacheDirectory, ILogger<WeatherCache> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _cacheDirectory = string.IsNullOrWhiteSpace(cacheDirectory)
        ? throw new ArgumentException("Cache directory must not be empty.", nameof(cacheDirectory))
        : cacheDirectory;

    /// <summary>
    /// Returns the cached payload for a date, or <see langword="null"/> when
    /// there is no usable cache entry and the caller should fetch upstream.
    /// </summary>
    /// <param name="date">The date whose weather is wanted.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The cached payload, or <see langword="null"/> on a miss.</returns>
    public async Task<OpenMeteoResponse?> TryGetAsync(
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var isoDate = FormatDate(date);
        string rawJson;

        try
        {
            rawJson = await File.ReadAllTextAsync(GetCachePath(isoDate), cancellationToken);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not read cached weather for {Date}; refetching.", isoDate);
            return null;
        }

        try
        {
            var payload = JsonSerializer.Deserialize<OpenMeteoResponse>(rawJson, JsonOptions);

            if (payload is not null && ContainsDate(payload, isoDate))
            {
                return payload;
            }

            logger.LogWarning(
                "Cached weather for {Date} did not contain that date; refetching.",
                isoDate);
            return null;
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Cached weather for {Date} was not valid JSON; refetching.", isoDate);
            return null;
        }
    }

    /// <summary>
    /// Stores a fetched payload under its date. Payloads that do not contain
    /// the requested date are refused, and write failures degrade to no
    /// caching instead of failing the caller's request.
    /// </summary>
    /// <param name="date">The date the payload was fetched for.</param>
    /// <param name="result">The raw JSON and parsed payload from the client.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes when the write attempt is done.</returns>
    public async Task SaveAsync(
        DateOnly date,
        OpenMeteoFetchResult result,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(result);

        var isoDate = FormatDate(date);

        if (!ContainsDate(result.Response, isoDate))
        {
            logger.LogWarning(
                "Refusing to cache weather for {Date} because the payload does not contain that date.",
                isoDate);
            return;
        }

        var tempPath = Path.Combine(
            _cacheDirectory,
            $".{isoDate}.{Guid.NewGuid():N}.tmp");

        try
        {
            Directory.CreateDirectory(_cacheDirectory);
            await File.WriteAllTextAsync(tempPath, result.RawJson, cancellationToken);
            File.Move(tempPath, GetCachePath(isoDate), overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not cache weather for {Date}; continuing without caching.", isoDate);
        }
        finally
        {
            TryDelete(tempPath);
        }
    }

    private static bool ContainsDate(OpenMeteoResponse payload, string isoDate) =>
        payload.Daily?.Time?.Contains(isoDate, StringComparer.Ordinal) == true;

    private static string FormatDate(DateOnly date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private string GetCachePath(string isoDate) =>
        Path.Combine(_cacheDirectory, $"{isoDate}.json");

    private void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not delete temporary cache file {Path}.", path);
        }
    }
}