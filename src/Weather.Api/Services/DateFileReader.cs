namespace Weather.Api.Services;

/// <summary>
/// Reads raw date lines from disk while omitting blank or whitespace-only lines.
/// </summary>
public sealed class DateFileReader
{
    /// <summary>
    /// Reads all non-empty trimmed lines from the specified dates file.
    /// </summary>
    /// <param name="filePath">Resolved path to the input dates file.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous read.</param>
    /// <returns>List of trimmed non-empty lines.</returns>
    /// <exception cref="FileNotFoundException">Thrown when <paramref name="filePath"/> does not exist.</exception>
    public async Task<IReadOnlyList<string>> ReadNonEmptyLinesAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Dates input file not found at '{filePath}'.", filePath);
        }

        var lines = await File.ReadAllLinesAsync(filePath, cancellationToken);
        return [.. lines
            .Select(line => line.Trim())
            .Where(line => !string.IsNullOrWhiteSpace(line))];
    }
}
