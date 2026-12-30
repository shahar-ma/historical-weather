using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Weather.Api.Services;

namespace Weather.Api.Tests;

/// <summary>
/// Unit tests for <see cref="OpenMeteoClient"/> request construction and
/// error contract, using a stub transport instead of the network.
/// </summary>
public sealed class OpenMeteoClientTests
{
    private const string ValidPayload = """
        {
          "daily": {
            "time": ["2021-02-27"],
            "temperature_2m_max": [61.5],
            "temperature_2m_min": [40.2],
            "precipitation_sum": [0.04]
          }
        }
        """;

    private static OpenMeteoClient CreateClient(StubHttpMessageHandler handler) =>
        new(
            new HttpClient(handler),
            Options.Create(new WeatherOptions()),
            NullLogger<OpenMeteoClient>.Instance);

    private static HttpResponseMessage JsonResponse(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    /// <summary>
    /// Verifies the request targets the archive endpoint with ISO dates,
    /// the three daily variables, timezone, and Fahrenheit/inch units.
    /// </summary>
    [Fact]
    public async Task GetDailyWeatherAsync_BuildsArchiveRequestWithExpectedQuery()
    {
        var handler = new StubHttpMessageHandler(JsonResponse(ValidPayload));
        var client = CreateClient(handler);

        await client.GetDailyWeatherAsync(new DateOnly(2021, 2, 27), CancellationToken.None);

        Assert.NotNull(handler.LastRequest);
        var uri = Assert.IsType<Uri>(handler.LastRequest.RequestUri);
        Assert.Equal("archive-api.open-meteo.com", uri.Host);
        Assert.Equal("/v1/archive", uri.AbsolutePath);

        var query = QueryHelpers.ParseQuery(uri.Query);
        Assert.Equal("32.78", query["latitude"]);
        Assert.Equal("-96.8", query["longitude"]);
        Assert.Equal("2021-02-27", query["start_date"]);
        Assert.Equal("2021-02-27", query["end_date"]);
        Assert.Equal("temperature_2m_max,temperature_2m_min,precipitation_sum", query["daily"]);
        Assert.Equal("America/Chicago", query["timezone"]);
        Assert.Equal("fahrenheit", query["temperature_unit"]);
        Assert.Equal("inch", query["precipitation_unit"]);
    }

    /// <summary>
    /// Verifies a successful call returns the exact raw JSON for caching
    /// alongside the parsed payload.
    /// </summary>
    [Fact]
    public async Task GetDailyWeatherAsync_Success_ReturnsRawJsonAndParsedPayload()
    {
        var handler = new StubHttpMessageHandler(JsonResponse(ValidPayload));
        var client = CreateClient(handler);

        var result = await client.GetDailyWeatherAsync(new DateOnly(2021, 2, 27), CancellationToken.None);

        Assert.Equal(ValidPayload, result.RawJson);
        Assert.NotNull(result.Response);
        Assert.NotNull(result.Response.Daily);
        Assert.Equal(["2021-02-27"], result.Response.Daily.Time);
    }

    /// <summary>
    /// Verifies a non-success upstream status throws with the status preserved.
    /// </summary>
    [Fact]
    public async Task GetDailyWeatherAsync_Upstream503_ThrowsOpenMeteoException()
    {
        var handler = new StubHttpMessageHandler(JsonResponse("{}", HttpStatusCode.ServiceUnavailable));
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<OpenMeteoException>(
            () => client.GetDailyWeatherAsync(new DateOnly(2021, 2, 27), CancellationToken.None));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, exception.StatusCode);
        Assert.Equal(new DateOnly(2021, 2, 27), exception.Date);
    }

    /// <summary>
    /// Verifies malformed upstream JSON surfaces as a JsonException.
    /// </summary>
    [Fact]
    public async Task GetDailyWeatherAsync_MalformedJson_ThrowsJsonException()
    {
        var handler = new StubHttpMessageHandler(JsonResponse("not json"));
        var client = CreateClient(handler);

        await Assert.ThrowsAsync<JsonException>(
            () => client.GetDailyWeatherAsync(new DateOnly(2021, 2, 27), CancellationToken.None));

        handler = new StubHttpMessageHandler(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("null") });
        client = CreateClient(handler);
        await Assert.ThrowsAsync<JsonException>(
            () => client.GetDailyWeatherAsync(new DateOnly(2021, 2, 27), CancellationToken.None));
    }

    /// <summary>
    /// Verifies caller cancellation propagates instead of becoming an error result.
    /// </summary>
    [Fact]
    public async Task GetDailyWeatherAsync_CallerCancels_PropagatesCancellation()
    {
        var handler = new StubHttpMessageHandler(
            (_, token) => Task.FromCanceled<HttpResponseMessage>(token));
        var client = CreateClient(handler);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.GetDailyWeatherAsync(new DateOnly(2021, 2, 27), cts.Token));
    }
}