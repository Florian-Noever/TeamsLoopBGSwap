namespace TeamsLoopBGSwap.Core.Models;

public sealed record TeamsBackground(
    string FileName,
    string FullPath,
    string DisplayName,
    long SizeBytes,
    DateTime LastWriteTimeUtc);
