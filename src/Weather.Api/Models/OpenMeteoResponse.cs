using System.Text.Json.Serialization;

namespace Weather.Api.Models;

/// <summary>
/// Top-level deserialization contract for Open-Meteo archive API responses.
/// </summary>
public sealed class OpenMeteoResponse
{
    /// <summary>
    /// Gets or sets the index-aligned daily weather series.
    /// </summary>
    [JsonPropertyName("daily")]
    public OpenMeteoDaily? Daily { get; set; }
}

/// <summary>
/// Index-aligned daily arrays returned by the Open-Meteo historical weather endpoint.
/// </summary>
public sealed class OpenMeteoDaily
{
    /// <summary>
    /// Gets or sets the ISO-8601 date strings corresponding to each series index.
    /// </summary>
    [JsonPropertyName("time")]
    public List<string>? Time { get; set; }

    /// <summary>
    /// Gets or sets the minimum 2-meter temperature values for each date.
    /// </summary>
    [JsonPropertyName("temperature_2m_min")]
    public List<double?>? Temperature2mMin { get; set; }

    /// <summary>
    /// Gets or sets the maximum 2-meter temperature values for each date.
    /// </summary>
    [JsonPropertyName("temperature_2m_max")]
    public List<double?>? Temperature2mMax { get; set; }

    /// <summary>
    /// Gets or sets the daily precipitation sums for each date.
    /// </summary>
    [JsonPropertyName("precipitation_sum")]
    public List<double?>? PrecipitationSum { get; set; }
}
