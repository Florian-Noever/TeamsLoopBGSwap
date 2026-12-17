namespace TeamsLoopBGSwap.Core.Abstractions;

public interface IAppPaths
{
    string Root { get; }

    string SettingsFile { get; }

    string BackupManifestFile { get; }

    string BackupsFolder { get; }

    string ConvertedCacheFolder { get; }

    string PreviewCacheFolder { get; }

    string ThumbnailCacheFolder { get; }

    string LogsFolder { get; }
}
