namespace Weather.Api.Models;

/// <summary>
/// One input line that could not be parsed as a valid date.
/// </summary>
/// <param name="RawInput">The line as read from the dates file.</param>
/// <param name="Reason">Why the line was rejected.</param>
public sealed record InvalidDateEntry(
    string RawInput,
    string Reason);