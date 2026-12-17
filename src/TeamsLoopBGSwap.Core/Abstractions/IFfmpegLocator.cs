using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Abstractions;

public interface IFfmpegLocator
{
    IEnumerable<string> GetCandidatePaths(string? preferredPath);

    Task<FfmpegInstallation?> LocateAsync(string? preferredPath, CancellationToken cancellationToken = default);

    Task<FfmpegInstallation?> InspectAsync(string ffmpegPath, CancellationToken cancellationToken = default);
}
