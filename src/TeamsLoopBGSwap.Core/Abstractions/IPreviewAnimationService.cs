using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Abstractions;

public interface IPreviewAnimationService
{
    Task<PreviewAnimation?> LoadAsync(FfmpegInstallation ffmpeg, MediaInfo video, CancellationToken cancellationToken = default);
}
