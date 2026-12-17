namespace TeamsLoopBGSwap.Core.Models;

public sealed record PreparedMedia(
    string SourcePath,
    MediaInfo Source,
    string OutputPath,
    MediaInfo Output,
    VideoTarget Target);
