using TeamsLoopBGSwap.Core.Abstractions;

namespace TeamsLoopBGSwap.Core.Infrastructure;

public sealed class AppPaths(string root) : IAppPaths
{
    public const string ApplicationName = "TeamsLoopBGSwap";

    public string Root { get; } = root;

    public string SettingsFile => Path.Combine(Root, "settings.json");

    public string BackupManifestFile => Path.Combine(Root, "backups.json");

    public string BackupsFolder => Path.Combine(Root, "Backups");

    public string ConvertedCacheFolder => Path.Combine(Root, "Cache", "Converted");

    public string PreviewCacheFolder => Path.Combine(Root, "Cache", "Preview");

    public string ThumbnailCacheFolder => Path.Combine(Root, "Cache", "Thumbnails");

    public string LogsFolder => Path.Combine(Root, "Logs");

    public static AppPaths For(ISystemEnvironment environment) => new(Path.Combine(environment.LocalAppData, ApplicationName));
}
