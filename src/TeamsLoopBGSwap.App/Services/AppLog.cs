using Microsoft.Extensions.Logging;

namespace TeamsLoopBGSwap.App.Services;

internal static partial class AppLog
{
    [LoggerMessage(EventId = 1000, Level = LogLevel.Error, Message = "Unexpected error")]
    public static partial void UnhandledException(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 1001, Level = LogLevel.Warning, Message = "Background task failed")]
    public static partial void BackgroundTaskFailed(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Warning, Message = "Could not read the Teams background {File}")]
    public static partial void BackgroundReadFailed(ILogger logger, string file, Exception exception);

    [LoggerMessage(EventId = 1003, Level = LogLevel.Information, Message = "Applied {Source} to {Target}: {Result}")]
    public static partial void Applied(ILogger logger, string source, string target, TeamsLoopBGSwap.Core.Models.SwapError result);

    [LoggerMessage(EventId = 1004, Level = LogLevel.Error, Message = "Could not prepare {Source}")]
    public static partial void SourcePreparationFailed(ILogger logger, string source, Exception exception);

    [LoggerMessage(EventId = 1005, Level = LogLevel.Warning, Message = "Could not decode preview frames of {Video}; using the video player")]
    public static partial void PreviewFramesFailed(ILogger logger, string video, Exception exception);
}
