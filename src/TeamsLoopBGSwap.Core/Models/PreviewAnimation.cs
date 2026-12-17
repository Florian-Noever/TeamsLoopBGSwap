namespace TeamsLoopBGSwap.Core.Models;

public sealed class PreviewAnimation
{
    public const int BytesPerPixel = 4;

    private readonly long[] _frameEnds;

    public PreviewAnimation(int width, int height, IReadOnlyList<byte[]> frames, IReadOnlyList<TimeSpan> durations)
    {
        if (frames.Count == 0 || frames.Count != durations.Count)
        {
            throw new ArgumentException("Every frame needs exactly one duration.", nameof(durations));
        }

        Width = width;
        Height = height;
        Frames = frames;
        Durations = durations;
        _frameEnds = new long[durations.Count];
        long end = 0;
        for (var index = 0; index < durations.Count; index++)
        {
            end += Math.Max(1, durations[index].Ticks);
            _frameEnds[index] = end;
        }

        Length = TimeSpan.FromTicks(end);
    }

    public int Width { get; }

    public int Height { get; }

    public int Stride => Width * BytesPerPixel;

    public IReadOnlyList<byte[]> Frames { get; }

    public IReadOnlyList<TimeSpan> Durations { get; }

    public TimeSpan Length { get; }

    public int FrameIndexAt(TimeSpan elapsed)
    {
        var position = Math.Max(0, elapsed.Ticks) % Length.Ticks;
        var index = Array.BinarySearch(_frameEnds, position);
        return index >= 0 ? index + 1 : ~index;
    }
}
