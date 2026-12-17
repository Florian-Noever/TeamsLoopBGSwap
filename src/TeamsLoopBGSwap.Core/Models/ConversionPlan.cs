namespace TeamsLoopBGSwap.Core.Models;

public sealed record ConversionPlan(
    IReadOnlyList<string> Arguments,
    string Encoder,
    VideoTarget Target,
    TimeSpan ExpectedDuration,
    int? ExpectedFrameCount,
    IReadOnlyList<TimeSpan> ExpectedFrameDurations)
{
    public bool RequiresExactTiming => ExpectedFrameCount is not null && ExpectedFrameDurations.Count > 0;
}
