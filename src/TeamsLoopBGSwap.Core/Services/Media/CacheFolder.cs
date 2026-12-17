using System.IO.Abstractions;
using Microsoft.Extensions.Logging;
using TeamsLoopBGSwap.Core.Infrastructure;

namespace TeamsLoopBGSwap.Core.Services.Media;

internal static class CacheFolder
{
    public static string KeyFor(IFileInfo file, string discriminator) =>
        HexString.Sha256Of($"{file.FullName.ToUpperInvariant()}|{file.Length}|{file.LastWriteTimeUtc.Ticks}|{discriminator}").Substring(0, 32);

    public static void Trim(IFileSystem fileSystem, string folder, string searchPattern, int keep, string? protectedPath, ILogger logger)
    {
        if (!fileSystem.Directory.Exists(folder))
        {
            return;
        }

        var stale = fileSystem.Directory
            .EnumerateFiles(folder, searchPattern, SearchOption.TopDirectoryOnly)
            .Select(fileSystem.FileInfo.New)
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .Skip(keep)
            .Where(file => !string.Equals(file.FullName, protectedPath, StringComparison.OrdinalIgnoreCase));

        foreach (var file in stale)
        {
            try
            {
                file.Delete();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                CoreLog.CacheCleanupFailed(logger, file.FullName, exception);
            }
        }
    }
}
