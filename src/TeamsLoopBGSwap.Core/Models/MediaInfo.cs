namespace TeamsLoopBGSwap.Core.Models;

public enum MediaKind
{
    Video,
    AnimatedImage,
    StillImage
}

public sealed record MediaInfo
{
    public required string FilePath { get; init; }

    public required MediaKind Kind { get; init; }

    public int StreamIndex { get; init; }

    public int? AlphaStreamIndex { get; init; }

    public required string FormatName { get; init; }

    public required string CodecName { get; init; }

    public required int Width { get; init; }

    public required int Height { get; init; }

    public required TimeSpan Duration { get; init; }

    public long SizeBytes { get; init; }

    public string? PixelFormat { get; init; }

    public double? FrameRate { get; init; }

    public int? FrameCount { get; init; }

    public IReadOnlyList<TimeSpan> FrameDurations { get; init; } = [];

    public bool HasAlpha { get; init; }

    public bool HasAudio { get; init; }

    public bool IsHdr { get; init; }

    public bool HasVariableFrameTiming => FrameDurations.Distinct().Skip(1).Any();
}
