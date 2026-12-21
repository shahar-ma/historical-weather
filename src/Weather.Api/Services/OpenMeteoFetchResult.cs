using Weather.Api.Models;

namespace Weather.Api.Services;

/// <summary>
/// Result of one successful Open-Meteo archive request, carrying both
/// forms of the payload so callers never parse or serialize twice.
/// </summary>
/// <param name="RawJson">
/// The exact JSON body returned by Open-Meteo, stored verbatim in the
/// weather-data cache as the provenance record for the date.
/// </param>
/// <param name="Response">
/// The same payload deserialized into <see cref="OpenMeteoResponse"/>,
/// ready to map into an API entry without re-reading the raw text.
/// </param>
public sealed record OpenMeteoFetchResult(string RawJson, OpenMeteoResponse Response);
