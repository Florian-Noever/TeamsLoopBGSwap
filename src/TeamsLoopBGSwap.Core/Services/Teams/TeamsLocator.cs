using System.IO.Abstractions;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Services.Teams;

public sealed class TeamsLocator(IFileSystem fileSystem, ISystemEnvironment environment) : ITeamsLocator
{
    public const string PackagePrefix = "MSTeams_";
    private const string CustomPackageName = "Custom";
    private static readonly string[] BackgroundsRelativePath = ["LocalCache", "Microsoft", "MSTeams", "Backgrounds"];

    public IReadOnlyList<TeamsInstallation> FindInstallations()
    {
        var packagesRoot = fileSystem.Path.Combine(environment.LocalAppData, "Packages");
        if (!fileSystem.Directory.Exists(packagesRoot))
        {
            return [];
        }

        return fileSystem.Directory
            .EnumerateDirectories(packagesRoot, PackagePrefix + "*", SearchOption.TopDirectoryOnly)
            .Select(packageFolder => new TeamsInstallation(
                fileSystem.Path.GetFileName(packageFolder),
                packageFolder,
                fileSystem.Path.Combine([packageFolder, .. BackgroundsRelativePath])))
            .Where(installation => fileSystem.Directory.Exists(installation.BackgroundsFolder))
            .OrderByDescending(installation => fileSystem.Directory.GetLastWriteTimeUtc(installation.BackgroundsFolder))
            .ToList();
    }

    public TeamsInstallation? Locate(string? backgroundsFolderOverride)
    {
        if (!string.IsNullOrWhiteSpace(backgroundsFolderOverride) && fileSystem.Directory.Exists(backgroundsFolderOverride))
        {
            return FromCustomFolder(backgroundsFolderOverride!);
        }

        var installations = FindInstallations();
        return installations.Count > 0 ? installations[0] : null;
    }

    private TeamsInstallation FromCustomFolder(string folder)
    {
        var fullPath = fileSystem.Path.GetFullPath(folder);
        var segments = fullPath.Split([fileSystem.Path.DirectorySeparatorChar, fileSystem.Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
        var packageName = segments.LastOrDefault(segment => segment.StartsWith(PackagePrefix, StringComparison.OrdinalIgnoreCase)) ?? CustomPackageName;
        return new TeamsInstallation(packageName, fullPath, fullPath);
    }
}
