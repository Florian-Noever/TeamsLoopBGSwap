using Microsoft.Extensions.Logging;
using TeamsLoopBGSwap.Core.Abstractions;

namespace TeamsLoopBGSwap.Core.Infrastructure;

internal static partial class CoreLog
{
    [LoggerMessage(EventId = 100, Level = LogLevel.Information, Message = "Using FFmpeg {Path} ({Version})")]
    public static partial void FfmpegFound(ILogger logger, string path, string version);

    [LoggerMessage(EventId = 101, Level = LogLevel.Warning, Message = "FFmpeg was not found")]
    public static partial void FfmpegNotFound(ILogger logger);

    [LoggerMessage(EventId = 102, Level = LogLevel.Debug, Message = "Skipping FFmpeg candidate {Path}")]
    public static partial void FfmpegCandidateRejected(ILogger logger, string path, Exception? exception);

    [LoggerMessage(EventId = 103, Level = LogLevel.Information, Message = "winget finished with exit code {ExitCode}")]
    public static partial void WingetFinished(ILogger logger, int exitCode);

    [LoggerMessage(EventId = 200, Level = LogLevel.Information, Message = "Running ffmpeg {Arguments}")]
    public static partial void RunningFfmpeg(ILogger logger, string arguments);

    [LoggerMessage(EventId = 201, Level = LogLevel.Warning, Message = "ffmpeg exited with code {ExitCode}: {Error}")]
    public static partial void FfmpegFailed(ILogger logger, int exitCode, string error);

    [LoggerMessage(EventId = 202, Level = LogLevel.Warning, Message = "Converted output failed validation: {Problems}")]
    public static partial void ValidationFailed(ILogger logger, string problems);

    [LoggerMessage(EventId = 203, Level = LogLevel.Debug, Message = "Could not create a thumbnail for {Path}: {Error}")]
    public static partial void ThumbnailFailed(ILogger logger, string path, string error);

    [LoggerMessage(EventId = 204, Level = LogLevel.Debug, Message = "Could not clean up cache file {Path}")]
    public static partial void CacheCleanupFailed(ILogger logger, string path, Exception exception);

    [LoggerMessage(EventId = 205, Level = LogLevel.Information, Message = "No frame preview for {Path}: {FrameCount} frames do not fit the memory budget")]
    public static partial void PreviewFramesTooMany(ILogger logger, string path, int frameCount);

    [LoggerMessage(EventId = 206, Level = LogLevel.Warning, Message = "Could not decode preview frames of {Path}: {Error}")]
    public static partial void PreviewFramesFailed(ILogger logger, string path, string error);

    [LoggerMessage(EventId = 300, Level = LogLevel.Information, Message = "Backed up {File} to {BackupPath}")]
    public static partial void BackupCreated(ILogger logger, string file, string backupPath);

    [LoggerMessage(EventId = 301, Level = LogLevel.Information, Message = "{File} was changed outside this app; previous backup kept as {ArchivePath}")]
    public static partial void BackupArchived(ILogger logger, string file, string archivePath);

    [LoggerMessage(EventId = 302, Level = LogLevel.Information, Message = "Replaced {Target} with {Source}")]
    public static partial void FileReplaced(ILogger logger, string target, string source);

    [LoggerMessage(EventId = 303, Level = LogLevel.Warning, Message = "Could not replace {Target} ({Result})")]
    public static partial void FileReplaceFailed(ILogger logger, string target, FileWriteResult result, Exception exception);

    [LoggerMessage(EventId = 304, Level = LogLevel.Debug, Message = "Could not delete temporary file {Path}")]
    public static partial void TemporaryFileNotDeleted(ILogger logger, string path, Exception exception);

    [LoggerMessage(EventId = 400, Level = LogLevel.Warning, Message = "Could not read {Path}; using defaults")]
    public static partial void StoreReadFailed(ILogger logger, string path, Exception exception);

    [LoggerMessage(EventId = 401, Level = LogLevel.Warning, Message = "Watching the Teams backgrounds folder failed")]
    public static partial void WatcherFailed(ILogger logger, Exception exception);
}
