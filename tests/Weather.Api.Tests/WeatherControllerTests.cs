using System.Net;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Weather.Api.Controllers;
using Weather.Api.Models;
using Weather.Api.Services;

namespace Weather.Api.Tests;

/// <summary>
/// Covers the controller-only behavior: success delegation, mapping an
/// unreadable dates file to a generic 500 ProblemDetails, and letting
/// caller cancellation propagate.
/// </summary>
public sealed class WeatherControllerTests : IDisposable
{
    private readonly string _rootDirectory = Path.Combine(
        Path.GetTempPath(),
        $"historical-weather-controller-tests-{Guid.NewGuid():N}");

    private string DatesFilePath => Path.Combine(_rootDirectory, "dates.txt");

    private string CacheDirectory => Path.Combine(_rootDirectory, "weather-data");

    /// <summary>
    /// Valid and invalid dates return 200 with the aggregated response.
    /// </summary>
    [Fact]
    public async Task GetWeatherAsync_ValidAndInvalidDates_ReturnsOkWithAggregatedResponse()
    {
        await WriteDatesAsync("02/27/2021", "April 31, 2022");
        var handler = new StubHttpMessageHandler((request, _) => PayloadForRequest(request));
        var controller = CreateController(handler, DatesFilePath);

        var result = await controller.GetWeatherAsync(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<WeatherResponse>(ok.Value);
        Assert.Equal("Dallas, TX", response.Location);
        Assert.Equal("ok", Assert.Single(response.Entries).Status);
        Assert.Equal("April 31, 2022", Assert.Single(response.InvalidInputs).RawInput);
    }

    /// <summary>
    /// A missing dates file returns a generic 500 ProblemDetails that does
    /// not leak the local file path, and upstream is never called.
    /// </summary>
    [Fact]
    public async Task GetWeatherAsync_MissingDatesFile_ReturnsProblemDetailsWithoutLocalPath()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            throw new InvalidOperationException("Upstream must not be called without input dates."));
        var controller = CreateController(handler, DatesFilePath);

        var result = await controller.GetWeatherAsync(CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);

        var problem = Assert.IsType<ProblemDetails>(objectResult.Value);
        Assert.Equal("Weather data unavailable", problem.Title);
        Assert.Equal("The dates input file could not be read.", problem.Detail);
        Assert.DoesNotContain(
            _rootDirectory,
            problem.Detail ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Caller cancellation propagates instead of becoming a 500.
    /// </summary>
    [Fact]
    public async Task GetWeatherAsync_CallerCancels_PropagatesCancellation()
    {
        await WriteDatesAsync("02/27/2021");
        var handler = new StubHttpMessageHandler((request, _) => PayloadForRequest(request));
        var controller = CreateController(handler, DatesFilePath);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => controller.GetWeatherAsync(cancellation.Token));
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

    private WeatherController CreateController(
        StubHttpMessageHandler handler,
        string datesFilePath)
    {
        var options = Options.Create(new WeatherOptions());
        var client = new OpenMeteoClient(
            new HttpClient(handler),
            options,
            NullLogger<OpenMeteoClient>.Instance);
        var cache = new WeatherCache(
            CacheDirectory,
            NullLogger<WeatherCache>.Instance);
        var service = new WeatherService(
            new DateFileReader(),
            client,
            cache,
            options,
            datesFilePath,
            NullLogger<WeatherService>.Instance);

        return new WeatherController(
            service,
            NullLogger<WeatherController>.Instance);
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

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                "{\"daily\":{\"time\":[\"" + isoDate + "\"]," +
                "\"temperature_2m_max\":[61.5]," +
                "\"temperature_2m_min\":[40.2]," +
                "\"precipitation_sum\":[0.04]}}",
                Encoding.UTF8,
                "application/json"),
        });
    }
}