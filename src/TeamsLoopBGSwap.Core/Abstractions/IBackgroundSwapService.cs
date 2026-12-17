using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Abstractions;

public interface IBackgroundSwapService
{
    Task<SwapResult> ApplyAsync(TeamsInstallation installation, TeamsBackground target, PreparedMedia prepared, CancellationToken cancellationToken = default);

    Task<SwapResult> RestoreAsync(TeamsInstallation installation, TeamsBackground target, CancellationToken cancellationToken = default);

    Task<SwapResult> RestoreAllAsync(TeamsInstallation installation, CancellationToken cancellationToken = default);
}
