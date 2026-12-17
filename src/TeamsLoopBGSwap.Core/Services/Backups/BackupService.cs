using System.Globalization;
using System.IO.Abstractions;
using Microsoft.Extensions.Logging;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Infrastructure;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Services.Backups;

public sealed class BackupService(
    IFileSystem fileSystem,
    IAppPaths paths,
    IBackupRepository repository,
    IFileHasher hasher,
    TimeProvider timeProvider,
    ILogger<BackupService> logger) : IBackupService
{
    public string GetBackupFolder(TeamsInstallation installation) =>
        fileSystem.Path.Combine(paths.BackupsFolder, installation.PackageFamilyName);

    public string GetBackupPath(TeamsInstallation installation, BackupEntry entry) =>
        fileSystem.Path.Combine(GetBackupFolder(installation), entry.BackupFileName);

    public Task<BackupEntry?> FindAsync(TeamsInstallation installation, string fileName, CancellationToken cancellationToken = default) =>
        repository.FindAsync(installation.PackageFamilyName, fileName, cancellationToken);

    public async Task<BackgroundState> GetStateAsync(TeamsInstallation installation, TeamsBackground background, CancellationToken cancellationToken = default)
    {
        var entry = await FindAsync(installation, background.FileName, cancellationToken).ConfigureAwait(false);
        if (entry is null)
        {
            return BackgroundState.Original;
        }

        var currentHash = await hasher.ComputeSha256Async(background.FullPath, cancellationToken).ConfigureAwait(false);
        if (SameHash(currentHash, entry.AppliedSha256))
        {
            return BackgroundState.Replaced;
        }

        return SameHash(currentHash, entry.OriginalSha256) ? BackgroundState.Original : BackgroundState.ChangedExternally;
    }

    public async Task<BackupEntry> EnsureBackupAsync(TeamsInstallation installation, TeamsBackground background, CancellationToken cancellationToken = default)
    {
        var entry = await FindAsync(installation, background.FileName, cancellationToken).ConfigureAwait(false);
        var currentHash = await hasher.ComputeSha256Async(background.FullPath, cancellationToken).ConfigureAwait(false);
        if (entry is not null)
        {
            if (SameHash(currentHash, entry.AppliedSha256))
            {
                return entry;
            }

            var existingBackup = GetBackupPath(installation, entry);
            var backupExists = fileSystem.File.Exists(existingBackup);
            if (SameHash(currentHash, entry.OriginalSha256) && backupExists)
            {
                return entry;
            }

            if (backupExists)
            {
                ArchiveBackup(installation, entry, existingBackup);
            }
        }

        var created = await CreateBackupAsync(installation, background, currentHash, cancellationToken).ConfigureAwait(false);
        await repository.UpsertAsync(created, cancellationToken).ConfigureAwait(false);
        return created;
    }

    public async Task MarkAppliedAsync(TeamsInstallation installation, string fileName, string appliedSha256, string sourceName, CancellationToken cancellationToken = default)
    {
        var entry = await FindAsync(installation, fileName, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"{fileName} has to be backed up before it is replaced.");

        await repository.UpsertAsync(
            entry with { AppliedSha256 = appliedSha256, AppliedSourceName = sourceName, AppliedAt = timeProvider.GetUtcNow() },
            cancellationToken).ConfigureAwait(false);
    }

    public async Task MarkRestoredAsync(TeamsInstallation installation, string fileName, CancellationToken cancellationToken = default)
    {
        var entry = await FindAsync(installation, fileName, cancellationToken).ConfigureAwait(false);
        if (entry is null || !entry.IsApplied)
        {
            return;
        }

        await repository.UpsertAsync(entry with { AppliedSha256 = null, AppliedSourceName = null, AppliedAt = null }, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<BackupEntry>> GetAppliedAsync(TeamsInstallation installation, CancellationToken cancellationToken = default)
    {
        var entries = await repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return entries
            .Where(entry => entry.IsApplied && string.Equals(entry.PackageFamilyName, installation.PackageFamilyName, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private async Task<BackupEntry> CreateBackupAsync(TeamsInstallation installation, TeamsBackground background, string expectedHash, CancellationToken cancellationToken)
    {
        var folder = GetBackupFolder(installation);
        fileSystem.Directory.CreateDirectory(folder);
        var backupPath = fileSystem.Path.Combine(folder, background.FileName);
        var partialPath = backupPath + ".partial";

        fileSystem.File.Copy(background.FullPath, partialPath, overwrite: true);
        var copyHash = await hasher.ComputeSha256Async(partialPath, cancellationToken).ConfigureAwait(false);
        hasher.Invalidate(partialPath);
        if (!SameHash(copyHash, expectedHash))
        {
            fileSystem.File.Delete(partialPath);
            throw new IOException($"The backup copy of {background.FileName} does not match the original.");
        }

        if (fileSystem.File.Exists(backupPath))
        {
            fileSystem.File.Delete(backupPath);
        }

        fileSystem.File.Move(partialPath, backupPath);
        CoreLog.BackupCreated(logger, background.FileName, backupPath);
        return new BackupEntry
        {
            PackageFamilyName = installation.PackageFamilyName,
            FileName = background.FileName,
            BackupFileName = background.FileName,
            OriginalSha256 = expectedHash,
            OriginalSize = fileSystem.FileInfo.New(backupPath).Length,
            BackedUpAt = timeProvider.GetUtcNow()
        };
    }

    private void ArchiveBackup(TeamsInstallation installation, BackupEntry entry, string backupPath)
    {
        var stamp = timeProvider.GetUtcNow().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var archiveName = $"{fileSystem.Path.GetFileNameWithoutExtension(entry.BackupFileName)}.{stamp}{fileSystem.Path.GetExtension(entry.BackupFileName)}.bak";
        var archivePath = fileSystem.Path.Combine(GetBackupFolder(installation), archiveName);
        fileSystem.File.Move(backupPath, archivePath);
        CoreLog.BackupArchived(logger, entry.FileName, archivePath);
    }

    private static bool SameHash(string? first, string? second) =>
        first is not null && second is not null && string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
}
