using System.IO.Abstractions;

using Microsoft.Extensions.Options;

using Weather.Api.Models;

namespace Weather.Api.Services;

internal static class WeatherApiExtensions
{
    internal static bool ContainsDate(this OpenMeteoResponse? payload, string isoDate) =>
        payload?.Daily?.Time?.Contains(isoDate, StringComparer.Ordinal) == true;

    internal static void TryDeleteFile(this string path, ILogger logger, IFileSystem fileSystem)
    {
        try
        {
            if (fileSystem.File.Exists(path))
            {
                fileSystem.File.Delete(path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.TemporaryCacheFileDeleteFailed(ex, path);
        }
    }

    internal static void AddWeatherOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<WeatherOptions>()
            .Bind(configuration.GetSection(WeatherOptions.SectionName))
            .Validate(o => Uri.TryCreate(o.EndpointUrl, UriKind.Absolute, out var uri)
                           && uri.Scheme == Uri.UriSchemeHttps,
                      "Weather:EndpointUrl must be an absolute HTTPS URL.")
            .Validate(o => o.Latitude is >= -90 and <= 90, "Weather:Latitude must be between -90 and 90.")
            .Validate(o => o.Longitude is >= -180 and <= 180, "Weather:Longitude must be between -180 and 180.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.LocationName), "Weather:LocationName is required.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.Timezone), "Weather:Timezone is required.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.DatesFilePath), "Weather:DatesFilePath is required.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.CacheFolderPath), "Weather:CacheFolderPath is required.")
            .ValidateOnStart();
    }

    internal static IServiceCollection AddWeatherCache(this IServiceCollection services, string contentRootPath)
    {
        services.AddSingleton(sp =>
        {
            var weatherOptions = sp.GetRequiredService<IOptions<WeatherOptions>>().Value;
            var cacheDirectory = Path.IsPathRooted(weatherOptions.CacheFolderPath)
                ? weatherOptions.CacheFolderPath
                : Path.Combine(contentRootPath, weatherOptions.CacheFolderPath);

            return new WeatherCache(
                cacheDirectory,
                sp.GetRequiredService<ILogger<WeatherCache>>(),
                sp.GetRequiredService<IFileSystem>());
        });
        return services;
    }

    internal static IServiceCollection AddWeatherService(this IServiceCollection services, string contentRootPath)
    {
        services.AddScoped(sp =>
        {
            var weatherOptions = sp.GetRequiredService<IOptions<WeatherOptions>>().Value;
            var datesFilePath = Path.IsPathRooted(weatherOptions.DatesFilePath)
                ? weatherOptions.DatesFilePath
                : Path.Combine(contentRootPath, weatherOptions.DatesFilePath);

            return new WeatherService(
                sp.GetRequiredService<DateFileReader>(),
                sp.GetRequiredService<OpenMeteoClient>(),
                sp.GetRequiredService<WeatherCache>(),
                sp.GetRequiredService<IOptions<WeatherOptions>>(),
                datesFilePath,
                sp.GetRequiredService<ILogger<WeatherService>>());
        });
        return services;
    }
}