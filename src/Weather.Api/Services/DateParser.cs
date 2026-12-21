using System.Globalization;

namespace Weather.Api.Services;

/// <summary>
/// Parses input date strings using strict invariant-culture format matching.
/// </summary>
public static class DateParser
{
    private static readonly string[] SupportedFormats =
    [
        "MM/dd/yyyy",
        "MMMM d, yyyy",
        "MMM-dd-yyyy"
    ];

    /// <summary>
    /// Attempts to parse <paramref name="rawInput"/> into a <see cref="DateOnly"/> without calendar rollover.
    /// </summary>
    /// <param name="rawInput">Raw date string from input.</param>
    /// <returns>A <see cref="DateParseResult"/> describing success or failure.</returns>
    public static DateParseResult Parse(string rawInput)
    {
        var trimmed = rawInput.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return new DateParseResult(false, null, "Input is empty.");
        }

        return DateTime.TryParseExact(
            trimmed,
            SupportedFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var parsed)
            ? new DateParseResult(true, DateOnly.FromDateTime(parsed), null)
            : new DateParseResult(
            false,
            null,
            $"Unrecognized or calendar-invalid date '{trimmed}'."
        );
    }
}
