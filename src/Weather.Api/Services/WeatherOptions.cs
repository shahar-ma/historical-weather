namespace Weather.Api.Services;

/// <summary>
/// Configuration for the historical weather lookup, bound from the
/// "Weather" section of appsettings.json. Defaults describe Dallas, TX,
/// the location the exercise requires.
/// </summary>
public sealed class WeatherOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Weather";

    /// <summary>Open-Meteo archive endpoint, including the /v1/archive path.</summary>
    public string EndpointUrl { get; init; } = "https://archive-api.open-meteo.com/v1/archive";

    /// <summary>Display name of the configured location.</summary>
    public string LocationName { get; init; } = "Dallas, TX";

    /// <summary>Latitude of the configured location, -90 to 90.</summary>
    public double Latitude { get; init; } = 32.78;

    /// <summary>Longitude of the configured location, -180 to 180.</summary>
    public double Longitude { get; init; } = -96.80;

    /// <summary>IANA timezone sent to Open-Meteo so daily values align to local days.</summary>
    public string Timezone { get; init; } = "America/Chicago";

    /// <summary>Path to the dates input file, relative to the content root.</summary>
    public string DatesFilePath { get; init; } = "dates.txt";

    /// <summary>Folder holding cached per-date JSON, relative to the content root.</summary>
    public string CacheFolderPath { get; init; } = "weather-data";

    /// <summary>Gets or sets the requested temperature unit (for example, <c>fahrenheit</c>).</summary>
    public string TemperatureUnit { get; set; } = "fahrenheit";

    /// <summary>Gets or sets the requested precipitation unit (for example, <c>inch</c>).</summary>
    public string PrecipitationUnit { get; set; } = "inch";
}