using Weather.Api.Services;

namespace Weather.Api.Tests;

/// <summary>
/// Unit tests verifying file reading and blank-line filtering in <see cref="DateFileReader"/>.
/// </summary>
public sealed class DateFileReaderTests
{
    private readonly DateFileReader _reader = new();

    /// <summary>
    /// Verifies that non-empty lines are trimmed and blank/whitespace lines are skipped.
    /// </summary>
    [Fact]
    public async Task ReadNonEmptyLinesAsync_SkipsBlankLinesAndTrims()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dates-{Guid.NewGuid():N}.txt");
        try
        {
            await File.WriteAllTextAsync(path, @"  02/27/2021  

   
June 2, 2022
", CancellationToken.None);
            var lines = await _reader.ReadNonEmptyLinesAsync(path, CancellationToken.None);

            Assert.Equal(["02/27/2021", "June 2, 2022"], lines);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    /// <summary>
    /// Verifies that a missing input file throws <see cref="FileNotFoundException"/>.
    /// </summary>
    [Fact]
    public async Task ReadNonEmptyLinesAsync_MissingFile_ThrowsFileNotFoundException()
    {
        var missingPath = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.txt");
        var exception = await Assert.ThrowsAsync<FileNotFoundException>(() => _reader.ReadNonEmptyLinesAsync(missingPath, CancellationToken.None));
        Assert.Equal(missingPath, exception.FileName);
    }

    /// <summary>
    /// Verifies that a file containing only blank lines yields no entries.
    /// </summary>
    [Fact]
    public async Task ReadNonEmptyLinesAsync_OnlyBlankLines_ReturnsEmpty()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dates-{Guid.NewGuid():N}.txt");
        try
        {
            await File.WriteAllLinesAsync(path, ["", "   "], CancellationToken.None);

            var lines = await _reader.ReadNonEmptyLinesAsync(path, CancellationToken.None);

            Assert.Empty(lines);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
