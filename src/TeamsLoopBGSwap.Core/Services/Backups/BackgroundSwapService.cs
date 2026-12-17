using System.IO.Abstractions;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Infrastructure;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Services.Backups;

public sealed class BackgroundSwapService(
    IFileSystem fileSystem,
    IBackupService backups,
    ISafeFileWriter writer,
    IFileHasher hasher) : IBackgroundSwapService
{
    public async Task<SwapResult> ApplyAsync(TeamsInstallation installation, TeamsBackground target, PreparedMedia prepared, CancellationToken cancellationToken = default)
    {
        if (!fileSystem.File.Exists(prepared.OutputPath))
        {
            return SwapResult.Fail(SwapError.NotFound, "The converted video is missing. Pick your file again to convert it once more.");
        }

        if (!fileSystem.File.Exists(target.FullPath))
        {
            return SwapResult.Fail(SwapError.NotFound, $"{target.FileName} is no longer in the Teams backgrounds folder.");
        }

        try
        {
            await backups.EnsureBackupAsync(installation, target, cancellationToken).ConfigureAwait(false);
        }
        catch (IOException exception) when (SafeFileWriter.IsInUse(exception))
        {
            return InUse(target.FileName);
        }
        catch (IOException exception)
        {
            return SwapResult.Fail(SwapError.Failed, $"{target.FileName} could not be backed up: {exception.Message}");
        }
        catch (UnauthorizedAccessException)
        {
            return AccessDenied(target.FileName);
        }

        var write = await writer.ReplaceAsync(prepared.OutputPath, target.FullPath, cancellationToken).ConfigureAwait(false);
        if (write != FileWriteResult.Success)
        {
            return FromWriteResult(write, target.FileName);
        }

        hasher.Invalidate(target.FullPath);
        var expectedHash = await hasher.ComputeSha256Async(prepared.OutputPath, cancellationToken).ConfigureAwait(false);
        var actualHash = await hasher.ComputeSha256Async(target.FullPath, cancellationToken).ConfigureAwait(false);
        if (!string.Equals(expectedHash, actualHash, StringComparison.OrdinalIgnoreCase))
        {
            return SwapResult.Fail(SwapError.VerificationFailed, $"{target.FileName} does not contain the new video after writing it.");
        }

        await backups.MarkAppliedAsync(installation, target.FileName, actualHash, fileSystem.Path.GetFileName(prepared.SourcePath), cancellationToken).ConfigureAwait(false);
        return SwapResult.Success;
    }

    public async Task<SwapResult> RestoreAsync(TeamsInstallation installation, TeamsBackground target, CancellationToken cancellationToken = default)
    {
        var entry = await backups.FindAsync(installation, target.FileName, cancellationToken).ConfigureAwait(false);
        if (entry is null)
        {
            return SwapResult.Fail(SwapError.NoBackup, $"There is no backup of {target.FileName} yet. It is created the first time you replace it.");
        }

        return await RestoreEntryAsync(installation, entry, target.FullPath, cancellationToken).ConfigureAwait(false);
    }

    public async Task<SwapResult> RestoreAllAsync(TeamsInstallation installation, CancellationToken cancellationToken = default)
    {
        var failures = new List<string>();
        foreach (var entry in await backups.GetAppliedAsync(installation, cancellationToken).ConfigureAwait(false))
        {
            var targetPath = fileSystem.Path.Combine(installation.BackgroundsFolder, entry.FileName);
            var result = await RestoreEntryAsync(installation, entry, targetPath, cancellationToken).ConfigureAwait(false);
            if (!result.Succeeded)
            {
                failures.Add(result.Message ?? entry.FileName);
            }
        }

        return failures.Count == 0
            ? SwapResult.Success
            : SwapResult.Fail(SwapError.Failed, string.Join(Environment.NewLine, failures));
    }

    private async Task<SwapResult> RestoreEntryAsync(TeamsInstallation installation, BackupEntry entry, string targetPath, CancellationToken cancellationToken)
    {
        var backupPath = backups.GetBackupPath(installation, entry);
        if (!fileSystem.File.Exists(backupPath))
        {
            return SwapResult.Fail(SwapError.NoBackup, $"The backup of {entry.FileName} is missing: {backupPath}");
        }

        if (fileSystem.File.Exists(targetPath))
        {
            var currentHash = await hasher.ComputeSha256Async(targetPath, cancellationToken).ConfigureAwait(false);
            if (string.Equals(currentHash, entry.OriginalSha256, StringComparison.OrdinalIgnoreCase))
            {
                await backups.MarkRestoredAsync(installation, entry.FileName, cancellationToken).ConfigureAwait(false);
                return SwapResult.Success;
            }
        }

        var write = await writer.ReplaceAsync(backupPath, targetPath, cancellationToken).ConfigureAwait(false);
        if (write != FileWriteResult.Success)
        {
            return FromWriteResult(write, entry.FileName);
        }

        hasher.Invalidate(targetPath);
        var restoredHash = await hasher.ComputeSha256Async(targetPath, cancellationToken).ConfigureAwait(false);
        if (!string.Equals(restoredHash, entry.OriginalSha256, StringComparison.OrdinalIgnoreCase))
        {
            return SwapResult.Fail(SwapError.VerificationFailed, $"{entry.FileName} does not match its backup after restoring it.");
        }

        await backups.MarkRestoredAsync(installation, entry.FileName, cancellationToken).ConfigureAwait(false);
        return SwapResult.Success;
    }

    private static SwapResult FromWriteResult(FileWriteResult result, string fileName) => result switch
    {
        FileWriteResult.InUse => InUse(fileName),
        FileWriteResult.AccessDenied => AccessDenied(fileName),
        FileWriteResult.SourceMissing => SwapResult.Fail(SwapError.NotFound, $"The file to copy over {fileName} is missing."),
        _ => SwapResult.Fail(SwapError.Failed, $"{fileName} could not be replaced. See the log for details.")
    };

    private static SwapResult InUse(string fileName) =>
        SwapResult.Fail(SwapError.FileInUse, $"Windows reports that {fileName} is in use by another program. Close that program (for example Teams) and try again.");

    private static SwapResult AccessDenied(string fileName) =>
        SwapResult.Fail(SwapError.AccessDenied, $"Windows denied access to {fileName}.");
}
