using System.Globalization;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.App.ViewModels;

internal static class MediaFacts
{
    private static readonly CultureInfo Culture = CultureInfo.CurrentCulture;

    public static string KindLabel(MediaInfo info) => info.Kind switch
    {
        MediaKind.AnimatedImage => "Animated " + ImageFormatName(info.CodecName),
        MediaKind.StillImage => "Still image",
        _ => "Video"
    };

    public static IReadOnlyList<string> ForSource(MediaInfo info)
    {
        List<string> facts = [Dimensions(info)];
        if (info.Kind == MediaKind.AnimatedImage && info.FrameDurations.Count > 0)
        {
            facts.Add(string.Format(Culture, "{0} frames", info.FrameDurations.Count));
            var shortest = info.FrameDurations.Min().TotalMilliseconds;
            var longest = info.FrameDurations.Max().TotalMilliseconds;
            facts.Add(Math.Abs(shortest - longest) < 0.5
                ? string.Format(Culture, "{0:0} ms per frame", shortest)
                : string.Format(Culture, "{0:0}–{1:0} ms per frame", shortest, longest));
            facts.Add(string.Format(Culture, "{0:0.##} s loop", info.Duration.TotalSeconds));
        }
        else
        {
            facts.Add(CodecLabel(info.CodecName));
            facts.Add(FrameRateLabel(info.FrameRate));
            facts.Add(DurationLabel(info.Duration));
            if (info.HasAudio)
            {
                facts.Add("has audio");
            }
        }

        facts.Add(FileSize(info.SizeBytes));
        return [.. facts.Where(fact => fact.Length > 0)];
    }

    public static IReadOnlyList<string> ForTarget(MediaInfo info)
    {
        string[] facts = [Dimensions(info), CodecLabel(info.CodecName), FrameRateLabel(info.FrameRate), DurationLabel(info.Duration), FileSize(info.SizeBytes)];
        return [.. facts.Where(fact => fact.Length > 0)];
    }

    public static string OutputSummary(PreparedMedia prepared, ConversionOptions options)
    {
        var timing = prepared.Source.Kind == MediaKind.AnimatedImage
            ? options.FrameTiming == FrameTiming.Exact ? "exact frame timing (variable frame rate)" : "constant frame rate"
            : FrameRateLabel(prepared.Output.FrameRate);

        List<string> parts = ["MP4", "H.264", prepared.Target.ToString(), timing];
        if (prepared.Source.HasAudio)
        {
            parts.Add("audio removed");
        }

        parts.Add(FileSize(prepared.Output.SizeBytes));
        return "Output: " + string.Join(" · ", parts.Where(part => part.Length > 0));
    }

    public static string ProgressDetail(ConversionProgress progress, MediaInfo source) =>
        progress.TotalFrames is int total && total > 0
            ? string.Format(Culture, "Frame {0} of {1}{2}", Math.Min(progress.Frame, total), total, source.Kind == MediaKind.AnimatedImage ? " · keeping each frame's own timing" : string.Empty)
            : string.Format(Culture, "{0:P0} done", progress.Fraction);

    public static string FileSize(long bytes) => bytes switch
    {
        < 1024 => string.Format(Culture, "{0} B", bytes),
        < 1024 * 1024 => string.Format(Culture, "{0:0.#} KB", bytes / 1024d),
        < 1024L * 1024 * 1024 => string.Format(Culture, "{0:0.#} MB", bytes / 1048576d),
        _ => string.Format(Culture, "{0:0.##} GB", bytes / 1073741824d)
    };

    private static string Dimensions(MediaInfo info) =>
        info.Width > 0 && info.Height > 0 ? string.Format(Culture, "{0} × {1}", info.Width, info.Height) : string.Empty;

    private static string DurationLabel(TimeSpan duration) =>
        duration <= TimeSpan.Zero
            ? string.Empty
            : duration.TotalMinutes >= 1
                ? string.Format(Culture, "{0}:{1:00} min", (int)duration.TotalMinutes, duration.Seconds)
                : string.Format(Culture, "{0:0.##} s", duration.TotalSeconds);

    private static string FrameRateLabel(double? frameRate) =>
        frameRate is { } rate && rate > 0 ? string.Format(Culture, "{0:0.##} fps", rate) : string.Empty;

    private static string CodecLabel(string codec) => codec.ToUpperInvariant() switch
    {
        "H264" => "H.264",
        "HEVC" => "HEVC",
        "VP8" => "VP8",
        "VP9" => "VP9",
        "AV1" => "AV1",
        "PRORES" => "ProRes",
        "MPEG4" => "MPEG-4",
        _ => codec.ToUpperInvariant()
    };

    private static string ImageFormatName(string codec) => codec.ToUpperInvariant() switch
    {
        "GIF" => "GIF",
        "APNG" or "PNG" => "PNG",
        "WEBP" => "WebP",
        "AV1" => "AVIF",
        "JPEGXL" => "JPEG XL",
        _ => "image"
    };
}
