using System.Globalization;
using System.IO.Abstractions;
using Microsoft.Extensions.Logging;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Infrastructure;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Services.Media;

public sealed class FfmpegThumbnailService(
    IProcessRunner processRunner,
    IFileSystem fileSystem,
    IAppPaths paths,
    ILogger<FfmpegThumbnailService> logger) : IThumbnailService
{
    private const int ThumbnailWidth = 320;
    private const int CachedThumbnails = 200;

    public async Task<string?> GetThumbnailAsync(FfmpegInstallation ffmpeg, string mediaPath, TimeSpan position, CancellationToken cancellationToken = default)
    {
        var file = fileSystem.FileInfo.New(mediaPath);
        if (!file.Exists)
        {
            return null;
        }

        var seconds = position.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture);
        var thumbnailPath = fileSystem.Path.Combine(paths.ThumbnailCacheFolder, CacheFolder.KeyFor(file, "thumb@" + seconds) + ".png");
        if (fileSystem.File.Exists(thumbnailPath))
        {
            return thumbnailPath;
        }

        fileSystem.Directory.CreateDirectory(paths.ThumbnailCacheFolder);
        foreach (var seek in position > TimeSpan.Zero ? new[] { seconds, "0" } : ["0"])
        {
            var result = await processRunner.RunAsync(
                ffmpeg.FfmpegPath,
                ["-hide_banner", "-nostdin", "-y", "-v", "error", "-ss", seek, "-i", file.FullName, "-frames:v", "1", "-vf", $"scale={ThumbnailWidth}:-2", "-f", "image2", "-c:v", "png", thumbnailPath],
                cancellationToken: cancellationToken).ConfigureAwait(false);

            if (result.ExitCode == 0 && fileSystem.File.Exists(thumbnailPath) && fileSystem.FileInfo.New(thumbnailPath).Length > 0)
            {
                CacheFolder.Trim(fileSystem, paths.ThumbnailCacheFolder, "*.png", CachedThumbnails, thumbnailPath, logger);
                return thumbnailPath;
            }

            if (logger.IsEnabled(LogLevel.Debug))
            {
                var error = result.StandardError.Trim();
                CoreLog.ThumbnailFailed(logger, file.FullName, error);
            }
        }

        return null;
    }
}
