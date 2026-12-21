namespace Weather.Api.Services;

/// <summary>
/// Source-generated log messages for the weather API. Using
/// <see cref="LoggerMessageAttribute"/> avoids the params-array allocation
/// and argument boxing of the LogWarning and LogInformation extension
/// methods when a level is disabled, and keeps every template and event ID
/// in one place.
/// </summary>
public static partial class WeatherLogExtensions
{
    /// <summary>Open-Meteo answered with a non-success status code.</summary>
    /// <param name="logger">The caller's logger, carrying its category.</param>
    /// <param name="statusCode">HTTP status code returned by Open-Meteo.</param>
    /// <param name="date">ISO date that was requested.</param>
    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Warning,
        Message = "Open-Meteo returned HTTP {StatusCode} for {Date}.")]
    public static partial void OpenMeteoReturnedErrorStatus(
        this ILogger logger,
        int statusCode,
        string date);

    /// <summary>A cache file existed but could not be read.</summary>
    /// <param name="logger">The caller's logger, carrying its category.</param>
    /// <param name="exception">The read failure.</param>
    /// <param name="date">ISO date whose cache entry failed to read.</param>
    [LoggerMessage(
        EventId = 1101,
        Level = LogLevel.Warning,
        Message = "Could not read cached weather for {Date}; refetching.")]
    public static partial void CachedWeatherReadFailed(
        this ILogger logger,
        Exception exception,
        string date);

    /// <summary>A cache file parsed but did not contain the requested date.</summary>
    /// <param name="logger">The caller's logger, carrying its category.</param>
    /// <param name="date">ISO date missing from its cache entry.</param>
    [LoggerMessage(
        EventId = 1102,
        Level = LogLevel.Warning,
        Message = "Cached weather for {Date} did not contain that date; refetching.")]
    public static partial void CachedWeatherMissingDate(
        this ILogger logger,
        string date);

    /// <summary>A cache file contained invalid JSON.</summary>
    /// <param name="logger">The caller's logger, carrying its category.</param>
    /// <param name="exception">The JSON parse failure.</param>
    /// <param name="date">ISO date whose cache entry was corrupt.</param>
    [LoggerMessage(
        EventId = 1103,
        Level = LogLevel.Warning,
        Message = "Cached weather for {Date} was not valid JSON; refetching.")]
    public static partial void CachedWeatherInvalidJson(
        this ILogger logger,
        Exception exception,
        string date);

    /// <summary>An upstream payload was refused by the cache.</summary>
    /// <param name="logger">The caller's logger, carrying its category.</param>
    /// <param name="date">ISO date the payload failed to contain.</param>
    [LoggerMessage(
        EventId = 1104,
        Level = LogLevel.Warning,
        Message = "Refusing to cache weather for {Date} because the payload does not contain that date.")]
    public static partial void RefusingToCacheWeather(
        this ILogger logger,
        string date);

    /// <summary>Writing a cache entry failed and caching was skipped.</summary>
    /// <param name="logger">The caller's logger, carrying its category.</param>
    /// <param name="exception">The write failure.</param>
    /// <param name="date">ISO date that could not be cached.</param>
    [LoggerMessage(
        EventId = 1105,
        Level = LogLevel.Warning,
        Message = "Could not cache weather for {Date}; continuing without caching.")]
    public static partial void WeatherCacheWriteFailed(
        this ILogger logger,
        Exception exception,
        string date);

    /// <summary>A temporary cache file could not be cleaned up.</summary>
    /// <param name="logger">The caller's logger, carrying its category.</param>
    /// <param name="exception">The delete failure.</param>
    /// <param name="path">Path of the temporary file left behind.</param>
    [LoggerMessage(
        EventId = 1106,
        Level = LogLevel.Warning,
        Message = "Could not delete temporary cache file {Path}.")]
    public static partial void TemporaryCacheFileDeleteFailed(
        this ILogger logger,
        Exception exception,
        string path);

    /// <summary>A date was served from the JSON cache.</summary>
    /// <param name="logger">The caller's logger, carrying its category.</param>
    /// <param name="date">ISO date served from cache.</param>
    [LoggerMessage(
        EventId = 1201,
        Level = LogLevel.Information,
        Message = "Weather for {Date} served from cache.")]
    public static partial void WeatherServedFromCache(
        this ILogger logger,
        string date);

    /// <summary>A date was fetched from Open-Meteo.</summary>
    /// <param name="logger">The caller's logger, carrying its category.</param>
    /// <param name="date">ISO date fetched upstream.</param>
    [LoggerMessage(
        EventId = 1202,
        Level = LogLevel.Information,
        Message = "Weather for {Date} fetched from Open-Meteo.")]
    public static partial void WeatherFetchedFromOpenMeteo(
        this ILogger logger,
        string date);

    /// <summary>Open-Meteo failed for a date with an error status.</summary>
    /// <param name="logger">The caller's logger, carrying its category.</param>
    /// <param name="exception">The upstream failure.</param>
    /// <param name="date">ISO date that failed.</param>
    [LoggerMessage(
        EventId = 1203,
        Level = LogLevel.Warning,
        Message = "Open-Meteo failed for {Date}.")]
    public static partial void OpenMeteoRequestFailed(
        this ILogger logger,
        Exception exception,
        string date);

    /// <summary>Open-Meteo could not be reached for a date.</summary>
    /// <param name="logger">The caller's logger, carrying its category.</param>
    /// <param name="exception">The network failure.</param>
    /// <param name="date">ISO date that failed.</param>
    [LoggerMessage(
        EventId = 1204,
        Level = LogLevel.Warning,
        Message = "Could not reach Open-Meteo for {Date}.")]
    public static partial void OpenMeteoUnreachable(
        this ILogger logger,
        Exception exception,
        string date);

    /// <summary>Open-Meteo returned unreadable JSON for a date.</summary>
    /// <param name="logger">The caller's logger, carrying its category.</param>
    /// <param name="exception">The JSON parse failure.</param>
    /// <param name="date">ISO date that failed.</param>
    [LoggerMessage(
        EventId = 1205,
        Level = LogLevel.Warning,
        Message = "Open-Meteo returned unreadable JSON for {Date}.")]
    public static partial void OpenMeteoResponseUnreadable(
        this ILogger logger,
        Exception exception,
        string date);

    /// <summary>An Open-Meteo request timed out for a date.</summary>
    /// <param name="logger">The caller's logger, carrying its category.</param>
    /// <param name="exception">The timeout failure.</param>
    /// <param name="date">ISO date that timed out.</param>
    [LoggerMessage(
        EventId = 1206,
        Level = LogLevel.Warning,
        Message = "Open-Meteo request timed out for {Date}.")]
    public static partial void OpenMeteoRequestTimedOut(
        this ILogger logger,
        Exception exception,
        string date);

    /// <summary>The dates input file could not be read for a request.</summary>
    /// <param name="logger">The caller's logger, carrying its category.</param>
    /// <param name="exception">The read failure, including the local path.</param>
    [LoggerMessage(
        EventId = 1301,
        Level = LogLevel.Error,
        Message = "The dates input file could not be read.")]
    public static partial void DatesFileReadFailed(
        this ILogger logger,
        Exception exception);
}