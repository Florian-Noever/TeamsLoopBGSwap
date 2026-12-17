using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Abstractions;

public interface IThumbnailService
{
    Task<string?> GetThumbnailAsync(FfmpegInstallation ffmpeg, string mediaPath, TimeSpan position, CancellationToken cancellationToken = default);
}
