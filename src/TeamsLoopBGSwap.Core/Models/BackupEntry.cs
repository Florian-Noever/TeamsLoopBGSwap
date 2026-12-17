namespace TeamsLoopBGSwap.Core.Models;

public sealed record BackupEntry
{
    public required string PackageFamilyName { get; init; }

    public required string FileName { get; init; }

    public required string BackupFileName { get; init; }

    public required string OriginalSha256 { get; init; }

    public required long OriginalSize { get; init; }

    public required DateTimeOffset BackedUpAt { get; init; }

    public string? AppliedSha256 { get; init; }

    public string? AppliedSourceName { get; init; }

    public DateTimeOffset? AppliedAt { get; init; }

    public bool IsApplied => AppliedSha256 is not null;
}
