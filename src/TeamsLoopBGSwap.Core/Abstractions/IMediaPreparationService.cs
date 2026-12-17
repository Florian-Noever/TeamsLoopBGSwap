using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Abstractions;

public interface IMediaPreparationService
{
    Task<MediaInfo> ProbeSourceAsync(FfmpegInstallation ffmpeg, string sourcePath, CancellationToken cancellationToken = default);

    Task<VideoTarget> GetTargetAsync(FfmpegInstallation ffmpeg, TeamsBackground background, CancellationToken cancellationToken = default);

    Task<PreparedMedia> PrepareAsync(
        FfmpegInstallation ffmpeg,
        MediaInfo source,
        VideoTarget target,
        ConversionOptions options,
        IProgress<ConversionProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
