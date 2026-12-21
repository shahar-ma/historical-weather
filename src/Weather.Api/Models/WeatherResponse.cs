namespace Weather.Api.Models;

/// <summary>
/// Aggregated weather response for every line in the dates file.
/// </summary>
/// <param name="Location">Configured location name the weather is for.</param>
/// <param name="Timezone">Configured timezone the daily values are reported in.</param>
/// <param name="Entries">One entry per unique valid date, in input order.</param>
/// <param name="InvalidInputs">Lines that were not valid dates, with reasons.</param>
public sealed record WeatherResponse(
    string Location,
    string Timezone,
    IReadOnlyList<WeatherEntry> Entries,
    IReadOnlyList<InvalidDateEntry> InvalidInputs);
