using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Abstractions;

public interface IBackupRepository
{
    Task<IReadOnlyList<BackupEntry>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<BackupEntry?> FindAsync(string packageFamilyName, string fileName, CancellationToken cancellationToken = default);

    Task UpsertAsync(BackupEntry entry, CancellationToken cancellationToken = default);
}
