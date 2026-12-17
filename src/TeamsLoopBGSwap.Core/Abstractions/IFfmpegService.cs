using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Abstractions;

public interface IFfmpegService
{
    FfmpegInstallation? Current { get; }

    event EventHandler? Changed;

    Task<FfmpegInstallation?> RefreshAsync(CancellationToken cancellationToken = default);

    Task<FfmpegInstallation?> UseCustomPathAsync(string ffmpegPath, CancellationToken cancellationToken = default);
}
