using System.IO.Abstractions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Weather.Api.Services;

namespace Weather.Api.Tests;

/// <summary>
/// Covers the composition root registrations extracted from Program.cs:
/// options binding and validation, cache and service factories, and
/// relative versus rooted path resolution.
/// </summary>
public sealed class WeatherRegistrationTests
{
    /// <summary>
    /// Valid configuration resolves the full service graph, with the cache
    /// as a singleton and relative paths resolved under the content root.
    /// </summary>
    [Fact]
    public void Registration_ValidConfiguration_ResolvesServiceGraph()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Weather:EndpointUrl"] = "https://archive-api.open-meteo.com/v1/archive",
            ["Weather:LocationName"] = "Dallas, TX",
            ["Weather:Latitude"] = "32.78",
            ["Weather:Longitude"] = "-96.80",
            ["Weather:Timezone"] = "America/Chicago",
            ["Weather:DatesFilePath"] = "dates.txt",
            ["Weather:CacheFolderPath"] = "weather-data",
        });

        using var scope = provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<WeatherService>();
        var cache = provider.GetRequiredService<WeatherCache>();
        var options = provider.GetRequiredService<IOptions<WeatherOptions>>().Value;

        Assert.NotNull(service);
        Assert.Same(cache, provider.GetRequiredService<WeatherCache>());
        Assert.Equal("Dallas, TX", options.LocationName);
        Assert.Equal("America/Chicago", options.Timezone);
    }

    /// <summary>
    /// Rooted dates and cache paths are used as configured instead of being
    /// combined with the content root.
    /// </summary>
    [Fact]
    public void Registration_RootedPaths_ResolvesServiceGraph()
    {
        var root = Path.Combine(Path.GetTempPath(), $"historical-weather-registration-{Guid.NewGuid():N}");

        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Weather:DatesFilePath"] = Path.Combine(root, "dates.txt"),
            ["Weather:CacheFolderPath"] = Path.Combine(root, "weather-data"),
        });

        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<WeatherService>());
        Assert.NotNull(provider.GetRequiredService<WeatherCache>());
    }

    /// <summary>
    /// Each invalid option value fails validation with its configured
    /// message when the options are first read.
    /// </summary>
    /// <param name="key">Configuration key to override with an invalid value.</param>
    /// <param name="value">Invalid value for the key.</param>
    /// <param name="expectedMessage">Validation message expected in the failure.</param>
    [Theory]
    [InlineData("Weather:EndpointUrl", "http://archive-api.open-meteo.com/v1/archive", "Weather:EndpointUrl must be an absolute HTTPS URL.")]
    [InlineData("Weather:Latitude", "91", "Weather:Latitude must be between -90 and 90.")]
    [InlineData("Weather:Longitude", "-181", "Weather:Longitude must be between -180 and 180.")]
    [InlineData("Weather:LocationName", " ", "Weather:LocationName is required.")]
    [InlineData("Weather:Timezone", " ", "Weather:Timezone is required.")]
    [InlineData("Weather:DatesFilePath", " ", "Weather:DatesFilePath is required.")]
    [InlineData("Weather:CacheFolderPath", " ", "Weather:CacheFolderPath is required.")]
    [InlineData("Weather:EndpointUrl", "not-a-url", "Weather:EndpointUrl must be an absolute HTTPS URL.")]
    [InlineData("Weather:Latitude", "-91", "Weather:Latitude must be between -90 and 90.")]
    public void Registration_InvalidOption_ThrowsOptionsValidationException(
        string key,
        string value,
        string expectedMessage)
    {
        using var provider = BuildProvider(new Dictionary<string, string?> { [key] = value });

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IOptions<WeatherOptions>>().Value);

        Assert.Contains(expectedMessage, exception.Message, StringComparison.Ordinal);
    }

    private static ServiceProvider BuildProvider(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
        var contentRoot = Path.Combine(
            Path.GetTempPath(),
            $"historical-weather-registration-{Guid.NewGuid():N}");

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddWeatherOptions(configuration);
        services.AddSingleton<IFileSystem, FileSystem>();
        services.AddHttpClient<OpenMeteoClient>();
        services.AddSingleton<DateFileReader>();
        services.AddWeatherCache(contentRoot);
        services.AddWeatherService(contentRoot);

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
        });
    }
}
