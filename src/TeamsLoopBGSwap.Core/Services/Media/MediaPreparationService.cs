using System.Collections.Concurrent;
using System.Globalization;
using System.IO.Abstractions;
using Microsoft.Extensions.Logging;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Infrastructure;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Services.Media;

public sealed class MediaPreparationService(
    IMediaProbe probe,
    IConversionPlanner planner,
    IMediaConverter converter,
    IFileHasher hasher,
    IAppPaths paths,
    IFileSystem fileSystem,
    ILogger<MediaPreparationService> logger) : IMediaPreparationService
{
    private const int CachedConversions = 12;
    private readonly ConcurrentDictionary<string, VideoTarget> _targets = new(StringComparer.OrdinalIgnoreCase);

    public Task<MediaInfo> ProbeSourceAsync(FfmpegInstallation ffmpeg, string sourcePath, CancellationToken cancellationToken = default) =>
        probe.ProbeAsync(ffmpeg, sourcePath, cancellationToken);

    public async Task<VideoTarget> GetTargetAsync(FfmpegInstallation ffmpeg, TeamsBackground background, CancellationToken cancellationToken = default)
    {
        var key = string.Join("|", background.FullPath, background.SizeBytes.ToString(CultureInfo.InvariantCulture), background.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture));
        if (_targets.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var info = await probe.ProbeAsync(ffmpeg, background.FullPath, cancellationToken).ConfigureAwait(false);
        var target = info.Width >= 16 && info.Height >= 16
            ? new VideoTarget(info.Width & ~1, info.Height & ~1)
            : VideoTarget.Default;
        _targets[key] = target;
        return target;
    }

    public async Task<PreparedMedia> PrepareAsync(
        FfmpegInstallation ffmpeg,
        MediaInfo source,
        VideoTarget target,
        ConversionOptions options,
        IProgress<ConversionProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var plan = planner.Plan(source, target, options, ffmpeg);
        var sourceHash = await hasher.ComputeSha256Async(source.FilePath, cancellationToken).ConfigureAwait(false);
        string[] keyParts = [sourceHash, ConversionPlanner.Revision.ToString(CultureInfo.InvariantCulture), ffmpeg.VersionText, .. plan.Arguments];
        var cacheKey = HexString.Sha256Of(string.Join("\u001f", keyParts)).Substring(0, 32);
        var outputPath = fileSystem.Path.Combine(paths.ConvertedCacheFolder, cacheKey + ".mp4");

        if (fileSystem.File.Exists(outputPath))
        {
            var cached = await probe.ProbeAsync(ffmpeg, outputPath, cancellationToken).ConfigureAwait(false);
            progress?.Report(new ConversionProgress(1, plan.ExpectedFrameCount ?? 0, plan.ExpectedFrameCount));
            return new PreparedMedia(source.FilePath, source, outputPath, cached, target);
        }

        var output = await converter.ConvertAsync(ffmpeg, source.FilePath, plan, outputPath, progress, cancellationToken).ConfigureAwait(false);
        CacheFolder.Trim(fileSystem, paths.ConvertedCacheFolder, "*.mp4", CachedConversions, outputPath, logger);
        return new PreparedMedia(source.FilePath, source, outputPath, output, target);
    }
}
