using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Abstractions;

public interface IMediaProbe
{
    Task<MediaInfo> ProbeAsync(FfmpegInstallation ffmpeg, string path, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TimeSpan>> ProbeFrameDurationsAsync(FfmpegInstallation ffmpeg, string path, int streamIndex, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TimeSpan>> ProbePresentedFrameDurationsAsync(FfmpegInstallation ffmpeg, string path, CancellationToken cancellationToken = default);
}
