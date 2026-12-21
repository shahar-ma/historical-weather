using System.Net;

namespace Weather.Api.Services;

/// <summary>
/// Raised when Open-Meteo answers with a non-success HTTP status.
/// Carries the status code for logging and per-date error reporting
/// without echoing the upstream response body to API clients.
/// </summary>
public sealed class OpenMeteoException : Exception
{
    /// <summary>
    /// Creates the exception for a failed upstream response.
    /// </summary>
    /// <param name="statusCode">HTTP status returned by Open-Meteo.</param>
    /// <param name="date">Date whose weather was being fetched.</param>
    public OpenMeteoException(HttpStatusCode statusCode, DateOnly date)
        : base($"Open-Meteo returned {(int)statusCode} ({statusCode}) for {date:yyyy-MM-dd}.")
    {
        StatusCode = statusCode;
        Date = date;
    }

    /// <summary>HTTP status returned by Open-Meteo.</summary>
    public HttpStatusCode StatusCode { get; }

    /// <summary>Date whose weather was being fetched.</summary>
    public DateOnly Date { get; }
}