namespace Weather.Api.Services;

/// <summary>
/// Result of validating and parsing a raw date string.
/// </summary>
public sealed record DateParseResult
{
    private DateParseResult(bool isValid, DateOnly? date, string? errorReason)
    {
        IsValid = isValid;
        Date = date;
        ErrorReason = errorReason;
    }

    /// <summary>Whether the input matched a supported format and calendar date.</summary>
    public bool IsValid { get; }
    /// <summary>Parsed <see cref="DateOnly"/> when valid; otherwise <c>null</c>.</summary>
    public DateOnly? Date { get; }
    /// <summary>Validation failure reason when invalid; otherwise <c>null</c>.</summary>
    public string? ErrorReason { get; }

    /// <summary>
    /// Creates a successful result carrying the parsed date.
    /// </summary>
    /// <param name="date">The calendar date the input line represented.</param>
    /// <returns>A valid result with no error reason.</returns>
    public static DateParseResult Valid(DateOnly date) => new(true, date, null);

    /// <summary>
    /// Creates a failed result explaining why the input was rejected,
    /// for example a calendar-impossible date such as April 31.
    /// </summary>
    /// <param name="reason">Human-readable reason shown to the user.</param>
    /// <returns>An invalid result with no date.</returns>
    public static DateParseResult Invalid(string reason) =>
        new(false, null, string.IsNullOrWhiteSpace(reason)
            ? throw new ArgumentException("Reason is required.", nameof(reason))
            : reason);
}