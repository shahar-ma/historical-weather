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