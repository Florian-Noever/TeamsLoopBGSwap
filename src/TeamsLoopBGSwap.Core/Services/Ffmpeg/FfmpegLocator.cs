using System.IO.Abstractions;
using Microsoft.Extensions.Logging;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Infrastructure;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Services.Ffmpeg;

public sealed class FfmpegLocator(
    IFileSystem fileSystem,
    ISystemEnvironment environment,
    IProcessRunner processRunner,
    ILogger<FfmpegLocator> logger) : IFfmpegLocator
{
    private string ExecutableSuffix => environment.IsWindows ? ".exe" : string.Empty;

    private string FfmpegFileName => "ffmpeg" + ExecutableSuffix;

    private string FfprobeFileName => "ffprobe" + ExecutableSuffix;

    public IEnumerable<string> GetCandidatePaths(string? preferredPath)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var candidate in EnumerateCandidates(preferredPath))
        {
            if (seen.Add(candidate))
            {
                yield return candidate;
            }
        }
    }

    public async Task<FfmpegInstallation?> LocateAsync(string? preferredPath, CancellationToken cancellationToken = default)
    {
        foreach (var candidate in GetCandidatePaths(preferredPath))
        {
            var installation = await InspectAsync(candidate, cancellationToken).ConfigureAwait(false);
            if (installation is not null)
            {
                CoreLog.FfmpegFound(logger, installation.FfmpegPath, installation.VersionText);
                return installation;
            }
        }

        CoreLog.FfmpegNotFound(logger);
        return null;
    }

    public async Task<FfmpegInstallation?> InspectAsync(string ffmpegPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ffmpegPath) || !fileSystem.File.Exists(ffmpegPath))
        {
            return null;
        }

        var fullPath = fileSystem.Path.GetFullPath(ffmpegPath);
        var ffprobePath = FindFfprobe(fullPath);
        if (ffprobePath is null)
        {
            CoreLog.FfmpegCandidateRejected(logger, fullPath, null);
            return null;
        }

        try
        {
            var version = await processRunner.RunAsync(fullPath, ["-hide_banner", "-version"], cancellationToken: cancellationToken).ConfigureAwait(false);
            if (version.ExitCode != 0)
            {
                CoreLog.FfmpegCandidateRejected(logger, fullPath, null);
                return null;
            }

            var encoders = await processRunner.RunAsync(fullPath, ["-hide_banner", "-encoders"], cancellationToken: cancellationToken).ConfigureAwait(false);
            var filters = await processRunner.RunAsync(fullPath, ["-hide_banner", "-filters"], cancellationToken: cancellationToken).ConfigureAwait(false);
            var (text, parsedVersion) = FfmpegOutputParser.ParseVersion(version.StandardOutput);
            return new FfmpegInstallation(
                fullPath,
                ffprobePath,
                text,
                parsedVersion,
                FfmpegOutputParser.ParseEncoders(encoders.StandardOutput),
                FfmpegOutputParser.ParseFilters(filters.StandardOutput));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            CoreLog.FfmpegCandidateRejected(logger, fullPath, exception);
            return null;
        }
    }

    private IEnumerable<string> EnumerateCandidates(string? preferredPath)
    {
        if (!string.IsNullOrWhiteSpace(preferredPath))
        {
            yield return preferredPath!;
        }

        foreach (var directory in environment.GetPathDirectories())
        {
            yield return fileSystem.Path.Combine(directory, FfmpegFileName);
        }

        var winget = fileSystem.Path.Combine(environment.LocalAppData, "Microsoft", "WinGet");
        yield return fileSystem.Path.Combine(winget, "Links", FfmpegFileName);

        foreach (var packaged in FindWingetPackageExecutables(fileSystem.Path.Combine(winget, "Packages")))
        {
            yield return packaged;
        }

        foreach (var directory in WellKnownDirectories())
        {
            yield return fileSystem.Path.Combine(directory, FfmpegFileName);
        }
    }

    private List<string> FindWingetPackageExecutables(string packagesRoot)
    {
        if (!fileSystem.Directory.Exists(packagesRoot))
        {
            return [];
        }

        try
        {
            return fileSystem.Directory
                .EnumerateDirectories(packagesRoot, "Gyan.FFmpeg*", SearchOption.TopDirectoryOnly)
                .SelectMany(package => fileSystem.Directory.EnumerateFiles(package, FfmpegFileName, SearchOption.AllDirectories))
                .OrderByDescending(path => path, NaturalStringComparer.Instance)
                .ToList();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            CoreLog.FfmpegCandidateRejected(logger, packagesRoot, exception);
            return [];
        }
    }

    private IEnumerable<string> WellKnownDirectories()
    {
        if (!environment.IsWindows)
        {
            yield break;
        }

        yield return fileSystem.Path.Combine(environment.ProgramData, "chocolatey", "bin");
        yield return fileSystem.Path.Combine(environment.UserProfile, "scoop", "shims");
        yield return fileSystem.Path.Combine(environment.ProgramFiles, "ffmpeg", "bin");
        yield return @"C:\ffmpeg\bin";
    }

    private string? FindFfprobe(string ffmpegPath)
    {
        var sibling = fileSystem.Path.Combine(fileSystem.Path.GetDirectoryName(ffmpegPath) ?? string.Empty, FfprobeFileName);
        if (fileSystem.File.Exists(sibling))
        {
            return sibling;
        }

        return environment.GetPathDirectories()
            .Select(directory => fileSystem.Path.Combine(directory, FfprobeFileName))
            .FirstOrDefault(fileSystem.File.Exists);
    }
}
