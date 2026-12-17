namespace TeamsLoopBGSwap.Core.Abstractions;

public enum FileWriteResult
{
    Success,
    SourceMissing,
    InUse,
    AccessDenied,
    Failed
}

public interface ISafeFileWriter
{
    Task<FileWriteResult> ReplaceAsync(string sourcePath, string targetPath, CancellationToken cancellationToken = default);
}
