using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Abstractions;

public interface IBackupService
{
    string GetBackupFolder(TeamsInstallation installation);

    string GetBackupPath(TeamsInstallation installation, BackupEntry entry);

    Task<BackupEntry?> FindAsync(TeamsInstallation installation, string fileName, CancellationToken cancellationToken = default);

    Task<BackgroundState> GetStateAsync(TeamsInstallation installation, TeamsBackground background, CancellationToken cancellationToken = default);

    Task<BackupEntry> EnsureBackupAsync(TeamsInstallation installation, TeamsBackground background, CancellationToken cancellationToken = default);

    Task MarkAppliedAsync(TeamsInstallation installation, string fileName, string appliedSha256, string sourceName, CancellationToken cancellationToken = default);

    Task MarkRestoredAsync(TeamsInstallation installation, string fileName, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BackupEntry>> GetAppliedAsync(TeamsInstallation installation, CancellationToken cancellationToken = default);
}
