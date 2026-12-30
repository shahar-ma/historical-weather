using System.Net;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Weather.Api.Tests;

/// <summary>
/// Smoke tests that boot the real Program.cs composition root in both
/// environments. The dates file is empty, so no upstream call is made.
/// </summary>
public sealed class WeatherProgramTests : IDisposable
{
    private readonly string _rootDirectory = Path.Combine(
        Path.GetTempPath(),
        $"weather-program-tests-{Guid.NewGuid():N}");

    /// <summary>
    /// In Development the app boots, maps OpenAPI, and serves the weather
    /// endpoint with an empty dates file.
    /// </summary>
    [Fact]
    public async Task Program_Development_ServesWeatherEndpoint()
    {
        await using var factory = CreateFactory("Development");
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/weather", CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(CancellationToken.None);
        Assert.Contains("\"entries\":[]", body);
    }

    /// <summary>
    /// Outside Development the app boots with the exception handler and
    /// HTTPS redirection, so a plain HTTP request is redirected.
    /// </summary>
    [Fact]
    public async Task Program_Production_RedirectsHttpToHttps()
    {
        await using var factory = CreateFactory("Production");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://localhost"),
            AllowAutoRedirect = false,
        });

        using var response = await client.GetAsync("/api/weather", CancellationToken.None);

        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
    }

    /// <inheritdoc/>
    public void Dispose() => _rootDirectory.TryDeleteDirectory(new System.IO.Abstractions.FileSystem());

    private WebApplicationFactory<Program> CreateFactory(string environment)
    {
        Directory.CreateDirectory(_rootDirectory);
        var datesFilePath = Path.Combine(_rootDirectory, "dates.txt");
        File.WriteAllText(datesFilePath, string.Empty);

        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("https_port", "443");
            builder.UseSetting("Weather:EndpointUrl", "https://api.open-meteo.com/v1/archive");
            builder.UseSetting("Weather:Latitude", "32.78");
            builder.UseSetting("Weather:Longitude", "-96.8");
            builder.UseSetting("Weather:LocationName", "Dallas, TX");
            builder.UseSetting("Weather:Timezone", "America/Chicago");
            builder.UseSetting("Weather:DatesFilePath", datesFilePath);
            builder.UseSetting("Weather:CacheFolderPath", Path.Combine(_rootDirectory, "cache"));
        });
    }
}
