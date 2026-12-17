using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.App.ViewModels;

public sealed record OptionItem<T>(T Value, string Label);

internal static class OptionLists
{
    public static IReadOnlyList<OptionItem<ThemePreference>> Themes { get; } =
        [new(ThemePreference.System, "Use system setting"), new(ThemePreference.Light, "Light"), new(ThemePreference.Dark, "Dark")];

    public static IReadOnlyList<OptionItem<ScaleMode>> ScaleModes { get; } =
        [new(ScaleMode.Fill, "Fill (crop)"), new(ScaleMode.Fit, "Fit (letterbox)"), new(ScaleMode.Stretch, "Stretch")];

    public static IReadOnlyList<OptionItem<FrameTiming>> FrameTimings { get; } =
        [new(FrameTiming.Exact, "Exact (variable frame rate)"), new(FrameTiming.Constant, "Constant (compatibility)")];

    public static IReadOnlyList<OptionItem<BackgroundFill>> BackgroundFills { get; } =
        [new(BackgroundFill.Black, "Black"), new(BackgroundFill.White, "White")];

    public static IReadOnlyList<OptionItem<FrameRateLimit>> FrameRateLimits { get; } =
        [new(FrameRateLimit.Fps30, "30 fps"), new(FrameRateLimit.Fps60, "60 fps"), new(FrameRateLimit.Original, "Keep original")];
}
