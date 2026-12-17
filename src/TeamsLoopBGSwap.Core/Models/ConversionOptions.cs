namespace TeamsLoopBGSwap.Core.Models;

public enum ScaleMode
{
    Fill,
    Fit,
    Stretch
}

public enum FrameTiming
{
    Exact,
    Constant
}

public enum BackgroundFill
{
    Black,
    White
}

public enum FrameRateLimit
{
    Fps30,
    Fps60,
    Original
}

public sealed record ConversionOptions
{
    public const int MinCrf = 14;
    public const int MaxCrf = 30;

    public ScaleMode ScaleMode { get; init; } = ScaleMode.Fill;

    public FrameTiming FrameTiming { get; init; } = FrameTiming.Exact;

    public int Crf { get; init; } = 20;

    public BackgroundFill BackgroundFill { get; init; } = BackgroundFill.Black;

    public FrameRateLimit FrameRateLimit { get; init; } = FrameRateLimit.Fps30;

    public bool PixelArtScaling { get; init; }
}
