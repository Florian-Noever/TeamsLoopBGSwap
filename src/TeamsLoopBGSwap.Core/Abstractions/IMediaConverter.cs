using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Abstractions;

public interface IMediaConverter
{
    Task<MediaInfo> ConvertAsync(
        FfmpegInstallation ffmpeg,
        string sourcePath,
        ConversionPlan plan,
        string outputPath,
        IProgress<ConversionProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
