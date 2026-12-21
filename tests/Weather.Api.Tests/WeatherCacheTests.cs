using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Weather.Api.Models;
using Weather.Api.Services;

namespace Weather.Api.Tests;

/// <summary>
/// Covers the cache hit, miss, corrupt, and wrong-date paths against a
/// throwaway temp directory.
/// </summary>
public sealed class WeatherCacheTests : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _cacheDirectory = Path.Combine(
        Path.GetTempPath(),
        $"historical-weather-cache-tests-{Guid.NewGuid():N}");

    private readonly WeatherCache _cache;

    /// <summary>
    /// Creates a cache pointed at a fresh temp directory.
    /// </summary>
    public WeatherCacheTests()
    {
        _cache = new WeatherCache(_cacheDirectory, NullLogger<WeatherCache>.Instance);
    }

    /// <summary>
    /// A date with no cache file is a miss, not an error.
    /// </summary>
    [Fact]
    public async Task TryGetAsync_MissingFile_ReturnsNull()
    {
        var cached = await _cache.TryGetAsync(new DateOnly(2021, 2, 27));

        Assert.Null(cached);
    }

    /// <summary>
    /// A saved payload round-trips as the exact raw JSON and parses back.
    /// </summary>
    [Fact]
    public async Task SaveAsync_ThenTryGetAsync_RoundTripsRawJsonAndPayload()
    {
        var date = new DateOnly(2021, 2, 27);
        var result = CreateFetchResult("2021-02-27");

        await _cache.SaveAsync(date, result);

        Assert.Equal(result.RawJson, await File.ReadAllTextAsync(CachePath(date)));

        var cached = await _cache.TryGetAsync(date);

        Assert.NotNull(cached);
        Assert.Contains("2021-02-27", cached.Daily!.Time!);
    }

    /// <summary>
    /// Corrupt cache content is a miss so the caller refetches.
    /// </summary>
    [Fact]
    public async Task TryGetAsync_CorruptJson_ReturnsNull()
    {
        var date = new DateOnly(2021, 2, 27);
        Directory.CreateDirectory(_cacheDirectory);
        await File.WriteAllTextAsync(CachePath(date), "not json");

        var cached = await _cache.TryGetAsync(date);

        Assert.Null(cached);
    }

    /// <summary>
    /// A cached payload for a different date is a miss, so it self-heals.
    /// </summary>
    [Fact]
    public async Task TryGetAsync_WrongDatePayload_ReturnsNull()
    {
        var date = new DateOnly(2021, 2, 27);
        Directory.CreateDirectory(_cacheDirectory);
        await File.WriteAllTextAsync(
            CachePath(date),
            CreateFetchResult("2021-02-28").RawJson);

        var cached = await _cache.TryGetAsync(date);

        Assert.Null(cached);
    }

    /// <summary>
    /// A payload that does not contain the requested date is never stored.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WrongDatePayload_DoesNotWriteFile()
    {
        var date = new DateOnly(2021, 2, 27);

        await _cache.SaveAsync(date, CreateFetchResult("2021-02-28"));

        Assert.False(File.Exists(CachePath(date)));
    }

    /// <summary>
    /// Saving twice replaces the file and leaves no temp files behind.
    /// </summary>
    [Fact]
    public async Task SaveAsync_Twice_OverwritesAndLeavesNoTempFiles()
    {
        var date = new DateOnly(2021, 2, 27);
        var first = CreateFetchResult("2021-02-27");
        var secondRaw = first.RawJson.Replace("61.5", "62.5", StringComparison.Ordinal);
        var second = new OpenMeteoFetchResult(secondRaw, Deserialize(secondRaw));

        await _cache.SaveAsync(date, first);
        await _cache.SaveAsync(date, second);

        Assert.Equal(secondRaw, await File.ReadAllTextAsync(CachePath(date)));
        Assert.Single(Directory.GetFiles(_cacheDirectory));
    }

    /// <summary>
    /// Removes the temp cache directory.
    /// </summary>
    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_cacheDirectory))
            {
                Directory.Delete(_cacheDirectory, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best effort cleanup of a temp directory.
        }
    }

    private string CachePath(DateOnly date) =>
        Path.Combine(_cacheDirectory, $"{date:yyyy-MM-dd}.json");

    private static OpenMeteoFetchResult CreateFetchResult(string isoDate)
    {
        var rawJson =
            "{\"daily\":{\"time\":[\"" + isoDate + "\"]," +
            "\"temperature_2m_max\":[61.5]," +
            "\"temperature_2m_min\":[40.2]," +
            "\"precipitation_sum\":[0.04]}}";

        return new OpenMeteoFetchResult(rawJson, Deserialize(rawJson));
    }

    private static OpenMeteoResponse Deserialize(string rawJson) =>
        JsonSerializer.Deserialize<OpenMeteoResponse>(rawJson, JsonOptions)!;
}