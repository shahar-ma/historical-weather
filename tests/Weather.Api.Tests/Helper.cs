using System.IO.Abstractions;

namespace Weather.Api.Tests;

internal static class Helper
{
    internal static void TryDeleteDirectory(this string path, IFileSystem fileSystem)
    {
        try
        {
            if (fileSystem.Directory.Exists(path))
            {
                fileSystem.Directory.Delete(path, true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"Could not delete temporary cache folder {path}", path);
        }
    }
}
