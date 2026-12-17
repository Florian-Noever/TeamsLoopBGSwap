using System.IO.Abstractions;
using Microsoft.Extensions.Logging;
using TeamsLoopBGSwap.Core.Abstractions;

namespace TeamsLoopBGSwap.Core.Infrastructure;

public sealed class SafeFileWriter(IFileSystem fileSystem, ILogger<SafeFileWriter> logger) : ISafeFileWriter
{
    private const string TemporarySuffix = ".tlbs.tmp";
    private const int MaxAttempts = 4;
    private static readonly int[] InUseErrorCodes = [32, 33, 1175, 1176, 1177];

    public async Task<FileWriteResult> ReplaceAsync(string sourcePath, string targetPath, CancellationToken cancellationToken = default)
    {
        if (!fileSystem.File.Exists(sourcePath))
        {
            return FileWriteResult.SourceMissing;
        }

        var temporaryPath = targetPath + TemporarySuffix;
        try
        {
            fileSystem.File.Copy(sourcePath, temporaryPath, overwrite: true);
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    MoveIntoPlace(temporaryPath, targetPath);
                    CoreLog.FileReplaced(logger, targetPath, sourcePath);
                    return FileWriteResult.Success;
                }
                catch (IOException exception) when (IsInUse(exception) && attempt < MaxAttempts)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(250 * attempt), cancellationToken).ConfigureAwait(false);
                }
            }
        }
        catch (IOException exception) when (IsInUse(exception))
        {
            CoreLog.FileReplaceFailed(logger, targetPath, FileWriteResult.InUse, exception);
            return FileWriteResult.InUse;
        }
        catch (UnauthorizedAccessException exception)
        {
            CoreLog.FileReplaceFailed(logger, targetPath, FileWriteResult.AccessDenied, exception);
            return FileWriteResult.AccessDenied;
        }
        catch (IOException exception)
        {
            CoreLog.FileReplaceFailed(logger, targetPath, FileWriteResult.Failed, exception);
            return FileWriteResult.Failed;
        }
        finally
        {
            TryDelete(temporaryPath);
        }
    }

    public static bool IsInUse(IOException exception) => InUseErrorCodes.Contains(exception.HResult & 0xFFFF);

    private void MoveIntoPlace(string temporaryPath, string targetPath)
    {
        if (!fileSystem.File.Exists(targetPath))
        {
            fileSystem.File.Move(temporaryPath, targetPath);
            return;
        }

        try
        {
            fileSystem.File.Replace(temporaryPath, targetPath, null, ignoreMetadataErrors: true);
        }
        catch (PlatformNotSupportedException)
        {
            fileSystem.File.Copy(temporaryPath, targetPath, overwrite: true);
        }
    }

    private void TryDelete(string path)
    {
        try
        {
            if (fileSystem.File.Exists(path))
            {
                fileSystem.File.Delete(path);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            CoreLog.TemporaryFileNotDeleted(logger, path, exception);
        }
    }
}
