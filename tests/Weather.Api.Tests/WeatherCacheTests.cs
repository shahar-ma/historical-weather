using System.IO.Abstractions;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using Weather.Api.Models;
using Weather.Api.Services;

namespace Weather.Api.Tests;

/// <summary>
/// Covers the cache hit, miss, corrupt, and wrong-date paths against a
/// throwaway temp directory.
/// </summary>
public sealed class WeatherCacheTests : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _cacheDirectory = Path.Combine(
        Path.GetTempPath(),
        $"historical-weather-cache-tests-{Guid.NewGuid():N}");

    private readonly WeatherCache _cache;
    private readonly IFileSystem _fileSystem = new FileSystem();

    /// <summary>
    /// Creates a cache pointed at a fresh temp directory.
    /// </summary>
    public WeatherCacheTests()
    {
        _cache = new WeatherCache(_cacheDirectory, NullLogger<WeatherCache>.Instance, _fileSystem);
    }

    /// <summary>
    /// Validate all failure points for ContainsDate extension method.
    /// </summary>
    [Fact]
    public void ContainsDateFailureTests()
    {
        OpenMeteoResponse? payload = null;
        Assert.False(payload.ContainsDate(string.Empty));
        payload = new OpenMeteoResponse();
        Assert.False(payload.ContainsDate(string.Empty));
        payload.Daily = new OpenMeteoDaily();
        Assert.False(payload.ContainsDate(string.Empty));
        payload.Daily.Time = [];
        Assert.False(payload.ContainsDate(string.Empty));
    }

    /// <summary>
    /// Confirm that WeatherCache cannot be instantiated with an empty Path.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void EmptyCachePathThrowsException(string cacheFolder)
    {
        const string expected = "Cache directory must not be empty.";
        var argEx = Assert.Throws<ArgumentException>(() => new WeatherCache(cacheFolder, NullLogger<WeatherCache>.Instance, _fileSystem));
        Assert.StartsWith(expected, argEx.Message);
    }

    /// <summary>
    /// Validates cache file deletion exceptions.
    /// </summary>
    [Fact]
    public void RemoveCacheFileWithThrownException()
    {
        var fs = new Mock<IFileSystem>();
        fs.Setup(_ => _.File.Exists(It.IsAny<string?>())).Returns(true);
        fs.Setup(_ => _.File.Delete(It.IsAny<string>())).Throws(() => new FileNotFoundException("File not found"));
        const string path = "path\\to\\cache\\cache.file";
        path.TryDeleteFile(NullLogger<WeatherCache>.Instance, fs.Object);
        fs.Setup(_ => _.File.Delete(It.IsAny<string>())).Throws(() => new UnauthorizedAccessException("User Does not have permissions"));
        path.TryDeleteFile(NullLogger<WeatherCache>.Instance, fs.Object);
        fs.Verify(_ => _.File.Exists(It.IsAny<string?>()), Times.Exactly(2));
        fs.Setup(_ => _.File.Delete(It.IsAny<string>()));
        path.TryDeleteFile(NullLogger<WeatherCache>.Instance, fs.Object);
        fs.Verify(_ => _.File.Delete(It.IsAny<string>()), Times.Exactly(3));
    }

    /// <summary>
    /// Validates cache folder deletion exceptions.
    /// </summary>
    [Fact]
    public void RemoveCachePathWithThrownException()
    {
        var fs = new Mock<IFileSystem>();
        fs.Setup(_ => _.Directory.Exists(It.IsAny<string?>())).Returns(true);
        fs.Setup(_ => _.Directory.Delete(It.IsAny<string>(), true)).Throws(() => new DirectoryNotFoundException("Folder not found"));
        const string path = "path\\to\\cache";
        path.TryDeleteDirectory(fs.Object);
        fs.Setup(_ => _.Directory.Delete(It.IsAny<string>(), true)).Throws(() => new UnauthorizedAccessException("User Does not have permissions"));
        path.TryDeleteDirectory(fs.Object);
        fs.Verify(_ => _.Directory.Exists(It.IsAny<string?>()), Times.Exactly(2));
    }

    /// <summary>
    /// A date with no cache file is a miss, not an error.
    /// </summary>
    [Fact]
    public async Task TryGetAsync_MissingFile_ReturnsNull()
    {
        var cached = await _cache.TryGetAsync(new DateOnly(2021, 2, 27), CancellationToken.None);

        Assert.Null(cached);
    }

    /// <summary>
    /// A saved payload round-trips as the exact raw JSON and parses back.
    /// </summary>
    [Fact]
    public async Task SaveAsync_ThenTryGetAsync_RoundTripsRawJsonAndPayload()
    {
        var date = new DateOnly(2021, 2, 27);
        var result = CreateFetchResult("2021-02-27");

        await _cache.SaveAsync(date, result, CancellationToken.None);

        Assert.Equal(result.RawJson, await File.ReadAllTextAsync(CachePath(date), CancellationToken.None));

        var cached = await _cache.TryGetAsync(date, CancellationToken.None);

        Assert.NotNull(cached);
        Assert.Contains("2021-02-27", cached.Daily!.Time!);
    }

    /// <summary>
    /// Corrupt cache content is a miss so the caller refetches.
    /// </summary>
    [Fact]
    public async Task TryGetAsync_CorruptJson_ReturnsNull()
    {
        var date = new DateOnly(2021, 2, 27);
        Directory.CreateDirectory(_cacheDirectory);
        await File.WriteAllTextAsync(CachePath(date), "not json", CancellationToken.None);

        var cached = await _cache.TryGetAsync(date, CancellationToken.None);

        Assert.Null(cached);
    }

    /// <summary>
    /// A cached payload for a different date is a miss, so it self-heals.
    /// </summary>
    [Fact]
    public async Task TryGetAsync_WrongDatePayload_ReturnsNull()
    {
        var date = new DateOnly(2021, 2, 27);
        Directory.CreateDirectory(_cacheDirectory);
        await File.WriteAllTextAsync(CachePath(date), CreateFetchResult("2021-02-28").RawJson, CancellationToken.None);

        var cached = await _cache.TryGetAsync(date, CancellationToken.None);

        Assert.Null(cached);
    }

    /// <summary>
    /// A payload that does not contain the requested date is never stored.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WrongDatePayload_DoesNotWriteFile()
    {
        var date = new DateOnly(2021, 2, 27);

        await _cache.SaveAsync(date, CreateFetchResult("2021-02-28"), CancellationToken.None);

        Assert.False(File.Exists(CachePath(date)));
    }

    /// <summary>
    /// Saving twice replaces the file and leaves no temp files behind.
    /// </summary>
    [Fact]
    public async Task SaveAsync_Twice_OverwritesAndLeavesNoTempFiles()
    {
        var date = new DateOnly(2021, 2, 27);
        var first = CreateFetchResult("2021-02-27");
        var secondRaw = first.RawJson.Replace("61.5", "62.5", StringComparison.Ordinal);
        var second = new OpenMeteoFetchResult(secondRaw, Deserialize(secondRaw));

        await _cache.SaveAsync(date, first, CancellationToken.None);
        await _cache.SaveAsync(date, second, CancellationToken.None);

        Assert.Equal(secondRaw, await File.ReadAllTextAsync(CachePath(date), CancellationToken.None));
        Assert.Single(Directory.GetFiles(_cacheDirectory));
    }

    /// <summary>
    /// A cache read failure other than a missing file is a miss, so the
    /// caller refetches instead of failing.
    /// </summary>
    [Fact]
    public async Task TryGetAsync_ReadFailure_ReturnsNull()
    {
        var fs = new Mock<IFileSystem>();
        fs.Setup(_ => _.Path.Combine(It.IsAny<string>(), It.IsAny<string>()))
            .Returns((string left, string right) => Path.Combine(left, right));
        fs.Setup(_ => _.File.ReadAllTextAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Disk unavailable."));
        var cache = new WeatherCache(_cacheDirectory, NullLogger<WeatherCache>.Instance, fs.Object);

        var cached = await cache.TryGetAsync(new DateOnly(2021, 2, 27), CancellationToken.None);

        Assert.Null(cached);
    }

    /// <summary>
    /// A cache write failure degrades to no caching instead of failing
    /// the caller's request.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WriteFailure_DoesNotThrow()
    {
        var fs = new Mock<IFileSystem>();
        fs.Setup(_ => _.Path.Combine(It.IsAny<string>(), It.IsAny<string>()))
            .Returns((string left, string right) => Path.Combine(left, right));
        fs.Setup(_ => _.Directory.CreateDirectory(It.IsAny<string>()))
            .Throws(new UnauthorizedAccessException("Access denied."));
        fs.Setup(_ => _.File.Exists(It.IsAny<string?>())).Returns(false);
        var cache = new WeatherCache(_cacheDirectory, NullLogger<WeatherCache>.Instance, fs.Object);

        await cache.SaveAsync(new DateOnly(2021, 2, 27), CreateFetchResult("2021-02-27"), CancellationToken.None);

        fs.Verify(_ => _.Directory.CreateDirectory(_cacheDirectory), Times.Once);
    }

    /// <summary>
    /// An existing cache folder with no file for the date is a miss.
    /// </summary>
    [Fact]
    public async Task TryGetAsync_FolderExistsFileMissing_ReturnsNull()
    {
        Directory.CreateDirectory(_cacheDirectory);

        var cached = await _cache.TryGetAsync(new DateOnly(2021, 2, 27), CancellationToken.None);

        Assert.Null(cached);
    }

    /// <summary>
    /// An unauthorized cache read is a miss, so the caller refetches.
    /// </summary>
    [Fact]
    public async Task TryGetAsync_UnauthorizedRead_ReturnsNull()
    {
        var fs = new Mock<IFileSystem>();
        fs.Setup(_ => _.Path.Combine(It.IsAny<string>(), It.IsAny<string>()))
            .Returns((string left, string right) => Path.Combine(left, right));
        fs.Setup(_ => _.File.ReadAllTextAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("Access denied."));
        var cache = new WeatherCache(_cacheDirectory, NullLogger<WeatherCache>.Instance, fs.Object);

        var cached = await cache.TryGetAsync(new DateOnly(2021, 2, 27), CancellationToken.None);

        Assert.Null(cached);
    }

    /// <summary>
    /// An IO failure while writing degrades to no caching instead of
    /// failing the caller's request.
    /// </summary>
    [Fact]
    public async Task SaveAsync_IoWriteFailure_DoesNotThrow()
    {
        var fs = new Mock<IFileSystem>();
        fs.Setup(_ => _.Path.Combine(It.IsAny<string>(), It.IsAny<string>()))
            .Returns((string left, string right) => Path.Combine(left, right));
        fs.Setup(_ => _.Directory.CreateDirectory(It.IsAny<string>()))
            .Throws(new IOException("Disk full."));
        fs.Setup(_ => _.File.Exists(It.IsAny<string?>())).Returns(false);
        var cache = new WeatherCache(_cacheDirectory, NullLogger<WeatherCache>.Instance, fs.Object);

        await cache.SaveAsync(new DateOnly(2021, 2, 27), CreateFetchResult("2021-02-27"), CancellationToken.None);

        fs.Verify(_ => _.Directory.CreateDirectory(_cacheDirectory), Times.Once);
    }

    /// <summary>
    /// Removes the temp cache directory.
    /// </summary>
    public void Dispose()
    {
        _cacheDirectory.TryDeleteDirectory(_fileSystem);
    }

    private string CachePath(DateOnly date) =>
        Path.Combine(_cacheDirectory, $"{date:yyyy-MM-dd}.json");

    private static OpenMeteoFetchResult CreateFetchResult(string isoDate)
    {
        var rawJson =
            "{\"daily\":{\"time\":[\"" + isoDate + "\"]," +
            "\"temperature_2m_max\":[61.5]," +
            "\"temperature_2m_min\":[40.2]," +
            "\"precipitation_sum\":[0.04]}}";

        return new OpenMeteoFetchResult(rawJson, Deserialize(rawJson));
    }

    private static OpenMeteoResponse Deserialize(string rawJson) =>
        JsonSerializer.Deserialize<OpenMeteoResponse>(rawJson, JsonOptions)!;
}