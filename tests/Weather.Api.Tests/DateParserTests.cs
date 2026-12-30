using Weather.Api.Services;
using System.Globalization;
namespace Weather.Api.Tests;

/// <summary>
/// Unit tests verifying strict date parsing and calendar validation in <see cref="DateParser"/>.
/// </summary>
public sealed class DateParserTests
{
    /// <summary>
    /// Verifies that supported date formats parse into canonical ISO-8601 dates.
    /// </summary>
    /// <param name="raw">Raw date input string.</param>
    /// <param name="expectedIso">Expected normalized <c>yyyy-MM-dd</c> date.</param>
    [Theory]
    [InlineData("02/27/2021", "2021-02-27")]
    [InlineData("June 2, 2022", "2022-06-02")]
    [InlineData("Jul-13-2020", "2020-07-13")]
    [InlineData("  02/27/2021  ", "2021-02-27")]
    public void Parse_ValidFormats_ReturnsExpectedIsoDate(string raw, string expectedIso)
    {
        var result = DateParser.Parse(raw);

        Assert.True(result.IsValid);
        Assert.NotNull(result.Date);
        Assert.Null(result.ErrorReason);
        Assert.Equal(expectedIso, result.Date.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Verifies that malformed, empty, or calendar-impossible dates are rejected without throwing.
    /// </summary>
    /// <param name="raw">Invalid date input string.</param>
    [Theory]
    [InlineData("April 31, 2022")]
    [InlineData("02/30/2021")]
    [InlineData("not-a-date")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("null")]
    public void Parse_InvalidOrCalendarImpossibleDate_ReturnsInvalid(string raw)
    {
        var result = DateParser.Parse(raw);

        Assert.False(result.IsValid);
        Assert.Null(result.Date);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorReason));
    }

    /// <summary>
    /// An invalid result must carry a reason, so blank reasons are rejected.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Invalid_BlankReason_ThrowsArgumentException(string? reason)
    {
        var exception = Assert.Throws<ArgumentException>(() => DateParseResult.Invalid(reason!));

        Assert.Equal("reason", exception.ParamName);
        Assert.Contains("Reason is required.", exception.Message);
    }
}
