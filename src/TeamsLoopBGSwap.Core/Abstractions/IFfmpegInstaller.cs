namespace TeamsLoopBGSwap.Core.Abstractions;

public interface IFfmpegInstaller
{
    string DisplayCommand { get; }

    bool IsWingetAvailable();

    Task<int> InstallAsync(CancellationToken cancellationToken = default);
}
