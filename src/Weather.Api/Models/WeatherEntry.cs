namespace Weather.Api.Models;

/// <summary>
/// One valid date's weather result in the API response.
/// </summary>
/// <param name="Date">Normalized ISO date, yyyy-MM-dd.</param>
/// <param name="MinTemperatureF">Daily minimum temperature in Fahrenheit, when available.</param>
/// <param name="MaxTemperatureF">Daily maximum temperature in Fahrenheit, when available.</param>
/// <param name="PrecipitationInches">Daily precipitation sum in inches, when available.</param>
/// <param name="Status">ok, no-data, or error.</param>
/// <param name="ErrorMessage">Safe explanation for no-data and error entries.</param>
public sealed record WeatherEntry(
    string Date,
    double? MinTemperatureF,
    double? MaxTemperatureF,
    double? PrecipitationInches,
    string Status,
    string? ErrorMessage);