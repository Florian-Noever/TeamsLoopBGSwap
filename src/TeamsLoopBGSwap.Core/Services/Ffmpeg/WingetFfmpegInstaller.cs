using System.IO.Abstractions;
using Microsoft.Extensions.Logging;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Infrastructure;

namespace TeamsLoopBGSwap.Core.Services.Ffmpeg;

public sealed class WingetFfmpegInstaller(
    IVisibleConsoleRunner consoleRunner,
    ISystemEnvironment environment,
    IFileSystem fileSystem,
    ILogger<WingetFfmpegInstaller> logger) : IFfmpegInstaller
{
    public const string PackageId = "Gyan.FFmpeg";
    private const string ConsoleTitle = "Installing FFmpeg for TeamsLoopBGSwap";

    public string DisplayCommand => $"winget install --id {PackageId} -e";

    private static string FullCommand => $"winget install --id {PackageId} --exact --source winget --accept-package-agreements --accept-source-agreements";

    public bool IsWingetAvailable()
    {
        var appAlias = fileSystem.Path.Combine(environment.LocalAppData, "Microsoft", "WindowsApps", "winget.exe");
        return fileSystem.File.Exists(appAlias)
            || environment.GetPathDirectories().Any(directory => fileSystem.File.Exists(fileSystem.Path.Combine(directory, "winget.exe")));
    }

    public async Task<int> InstallAsync(CancellationToken cancellationToken = default)
    {
        var exitCode = await consoleRunner.RunAsync(ConsoleTitle, FullCommand, cancellationToken).ConfigureAwait(false);
        CoreLog.WingetFinished(logger, exitCode);
        return exitCode;
    }
}
