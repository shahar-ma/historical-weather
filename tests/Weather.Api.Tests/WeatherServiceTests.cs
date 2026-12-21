using System.Net;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Weather.Api.Services;

namespace Weather.Api.Tests;

/// <summary>
/// Covers aggregation, invalid inputs, cache reuse, partial upstream
/// failure, incomplete data, and duplicate-date handling.
/// </summary>
public sealed class WeatherServiceTests : IDisposable
{
    private readonly string _rootDirectory = Path.Combine(
        Path.GetTempPath(),
        $"historical-weather-service-tests-{Guid.NewGuid():N}");

    private string DatesFilePath => Path.Combine(_rootDirectory, "dates.txt");

    private string CacheDirectory => Path.Combine(_rootDirectory, "weather-data");

    /// <summary>
    /// Valid dates return entries, April 31 lands in invalid inputs, and
    /// successful fetches are cached.
    /// </summary>
    [Fact]
    public async Task GetWeatherAsync_ValidAndInvalidDates_ReturnsEntriesAndInvalidInputs()
    {
        await WriteDatesAsync("02/27/2021", "April 31, 2022", "June 2, 2022");
        var requestCount = 0;
        var handler = new StubHttpMessageHandler((request, _) =>
        {
            requestCount++;
            return PayloadForRequest(request);
        });

        var response = await CreateService(handler).GetWeatherAsync();

        Assert.Equal("Dallas, TX", response.Location);
        Assert.Equal("America/Chicago", response.Timezone);
        Assert.Equal(2, response.Entries.Count);
        Assert.All(response.Entries, entry => Assert.Equal("ok", entry.Status));
        Assert.Equal(61.5, response.Entries[0].MaxTemperatureF);
        Assert.Equal(40.2, response.Entries[0].MinTemperatureF);
        Assert.Equal(0.04, response.Entries[0].PrecipitationInches);

        var invalid = Assert.Single(response.InvalidInputs);
        Assert.Equal("April 31, 2022", invalid.RawInput);
        Assert.False(string.IsNullOrWhiteSpace(invalid.Reason));

        Assert.Equal(2, requestCount);
        Assert.True(File.Exists(Path.Combine(CacheDirectory, "2021-02-27.json")));
        Assert.True(File.Exists(Path.Combine(CacheDirectory, "2022-06-02.json")));
    }

    /// <summary>
    /// A second call for the same date is served from cache with no
    /// additional upstream request.
    /// </summary>
    [Fact]
    public async Task GetWeatherAsync_SecondCall_UsesCacheWithoutUpstreamRequest()
    {
        await WriteDatesAsync("02/27/2021");
        var requestCount = 0;
        var handler = new StubHttpMessageHandler((request, _) =>
        {
            requestCount++;
            return PayloadForRequest(request);
        });
        var service = CreateService(handler);

        await service.GetWeatherAsync();
        var second = await service.GetWeatherAsync();

        Assert.Equal(1, requestCount);
        Assert.Equal("ok", Assert.Single(second.Entries).Status);
    }

    /// <summary>
    /// An upstream 503 becomes an error entry and is never cached.
    /// </summary>
    [Fact]
    public async Task GetWeatherAsync_Upstream503_ReturnsErrorEntryAndDoesNotCache()
    {
        await WriteDatesAsync("02/27/2021");
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));

        var response = await CreateService(handler).GetWeatherAsync();

        var entry = Assert.Single(response.Entries);
        Assert.Equal("error", entry.Status);
        Assert.Null(entry.MaxTemperatureF);
        Assert.Contains("503", entry.ErrorMessage ?? string.Empty);
        Assert.False(File.Exists(Path.Combine(CacheDirectory, "2021-02-27.json")));
    }

    /// <summary>
    /// Null daily values become a no-data entry and are not cached.
    /// </summary>
    [Fact]
    public async Task GetWeatherAsync_NullDailyValues_ReturnsNoDataEntryAndDoesNotCache()
    {
        await WriteDatesAsync("02/27/2021");
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(
                "{\"daily\":{\"time\":[\"2021-02-27\"]," +
                "\"temperature_2m_max\":[null]," +
                "\"temperature_2m_min\":[null]," +
                "\"precipitation_sum\":[null]}}")));

        var response = await CreateService(handler).GetWeatherAsync();

        var entry = Assert.Single(response.Entries);
        Assert.Equal("no-data", entry.Status);
        Assert.Null(entry.MinTemperatureF);
        Assert.False(File.Exists(Path.Combine(CacheDirectory, "2021-02-27.json")));
    }

    /// <summary>
    /// The same valid date written in two formats produces one entry and
    /// one upstream request.
    /// </summary>
    [Fact]
    public async Task GetWeatherAsync_DuplicateValidDates_AreDeduplicated()
    {
        await WriteDatesAsync("02/27/2021", "February 27, 2021");
        var requestCount = 0;
        var handler = new StubHttpMessageHandler((request, _) =>
        {
            requestCount++;
            return PayloadForRequest(request);
        });

        var response = await CreateService(handler).GetWeatherAsync();

        Assert.Single(response.Entries);
        Assert.Equal(1, requestCount);
    }

    /// <summary>
    /// Removes the temp test directory.
    /// </summary>
    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_rootDirectory))
            {
                Directory.Delete(_rootDirectory, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best effort cleanup of a temp directory.
        }
    }

    private WeatherService CreateService(StubHttpMessageHandler handler)
    {
        var options = Options.Create(new WeatherOptions());
        var client = new OpenMeteoClient(
            new HttpClient(handler),
            options,
            NullLogger<OpenMeteoClient>.Instance);
        var cache = new WeatherCache(
            CacheDirectory,
            NullLogger<WeatherCache>.Instance);

        return new WeatherService(
            new DateFileReader(),
            client,
            cache,
            options,
            DatesFilePath,
            NullLogger<WeatherService>.Instance);
    }

    private async Task WriteDatesAsync(params string[] lines)
    {
        Directory.CreateDirectory(_rootDirectory);
        await File.WriteAllLinesAsync(DatesFilePath, lines);
    }

    private static Task<HttpResponseMessage> PayloadForRequest(HttpRequestMessage request)
    {
        var query = QueryHelpers.ParseQuery(request.RequestUri!.Query);
        var isoDate = query["start_date"].ToString();

        return Task.FromResult(JsonResponse(
            "{\"daily\":{\"time\":[\"" + isoDate + "\"]," +
            "\"temperature_2m_max\":[61.5]," +
            "\"temperature_2m_min\":[40.2]," +
            "\"precipitation_sum\":[0.04]}}"));
    }

    private static HttpResponseMessage JsonResponse(string body) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
}