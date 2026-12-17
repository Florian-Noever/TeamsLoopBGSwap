using System.Globalization;
using System.Text;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Services.Media;

public sealed class ConversionPlanner : IConversionPlanner
{
    public const int Revision = 1;
    private const int MinConstantFps = 10;
    private const int MaxConstantFps = 60;
    private const string ToneMapChain = "zscale=t=linear:npl=100,format=gbrpf32le,zscale=p=bt709,tonemap=tonemap=hable:desat=0,zscale=t=bt709:m=bt709:r=tv";

    public ConversionPlan Plan(MediaInfo source, VideoTarget target, ConversionOptions options, FfmpegInstallation ffmpeg)
    {
        if (source.Kind == MediaKind.StillImage)
        {
            throw new MediaConversionException("This is a still image. Teams already supports still backgrounds: use “Add new” in Teams' video effects.");
        }

        var encoder = ffmpeg.H264Encoder
            ?? throw new MediaConversionException("This FFmpeg build has no H.264 encoder (libx264, h264_mf or libopenh264). Install the full build with “winget install Gyan.FFmpeg”.");

        var animated = source.Kind == MediaKind.AnimatedImage;
        var constantRate = animated && options.FrameTiming == FrameTiming.Constant ? ConstantFrameRate(source.FrameDurations) : null;
        var videoRateCap = animated ? null : FrameRateCap(options.FrameRateLimit, source.FrameRate);
        var outputRate = constantRate ?? videoRateCap;
        var exactTiming = animated && constantRate is null;

        List<string> arguments =
        [
            "-filter_complex", BuildFilterGraph(source, target, options, ffmpeg, outputRate),
            "-map", "[v]",
            "-fps_mode", outputRate is null ? "passthrough" : "cfr"
        ];

        if (outputRate is null)
        {
            arguments.AddRange(["-enc_time_base", animated ? "1:1000" : "demux"]);
        }

        if (exactTiming)
        {
            arguments.AddRange(["-frames:v", MediaValues.Invariant(source.FrameDurations.Count)]);
        }
        else if (animated)
        {
            arguments.AddRange(["-t", MediaValues.FormatSeconds(source.Duration)]);
        }

        arguments.AddRange(EncoderArguments(encoder, options.Crf, animated));
        arguments.AddRange(["-an", "-sn", "-dn", "-map_metadata", "-1", "-movflags", "+faststart"]);

        return new ConversionPlan(
            arguments,
            encoder,
            target,
            source.Duration,
            exactTiming ? source.FrameDurations.Count : null,
            exactTiming ? source.FrameDurations : []);
    }

    public static string ConstantFrameRate(IReadOnlyList<TimeSpan> frameDurations)
    {
        var milliseconds = frameDurations.Select(duration => Math.Max(1L, (long)Math.Round(duration.TotalMilliseconds))).ToList();
        if (milliseconds.Count == 0)
        {
            return "30";
        }

        var frameStep = milliseconds.Aggregate(GreatestCommonDivisor);
        var multiplier = Math.Max(1L, (long)Math.Ceiling(MinConstantFps * frameStep / 1000d));
        var numerator = 1000L * multiplier;
        if ((double)numerator / frameStep > MaxConstantFps)
        {
            return MediaValues.Invariant(MaxConstantFps);
        }

        var divisor = GreatestCommonDivisor(numerator, frameStep);
        var reducedNumerator = numerator / divisor;
        var reducedDenominator = frameStep / divisor;
        return reducedDenominator == 1
            ? MediaValues.Invariant(reducedNumerator)
            : $"{MediaValues.Invariant(reducedNumerator)}/{MediaValues.Invariant(reducedDenominator)}";
    }

    public static string ScaleFilter(VideoTarget target, ScaleMode mode, bool pixelArt, string padColor)
    {
        var width = MediaValues.Invariant(target.Width);
        var height = MediaValues.Invariant(target.Height);
        var flags = pixelArt ? "neighbor" : "lanczos";
        return mode switch
        {
            ScaleMode.Fit => $"scale={width}:{height}:force_original_aspect_ratio=decrease:force_divisible_by=2:flags={flags},pad={width}:{height}:(ow-iw)/2:(oh-ih)/2:color={padColor}",
            ScaleMode.Stretch => $"scale={width}:{height}:flags={flags}",
            _ => $"scale={width}:{height}:force_original_aspect_ratio=increase:force_divisible_by=2:flags={flags},crop={width}:{height}"
        };
    }

    private static string BuildFilterGraph(MediaInfo source, VideoTarget target, ConversionOptions options, FfmpegInstallation ffmpeg, string? outputRate)
    {
        var color = options.BackgroundFill == BackgroundFill.White ? "white" : "black";
        var graph = new StringBuilder();
        var input = "[0:" + MediaValues.Invariant(source.StreamIndex) + "]";
        if (source.AlphaStreamIndex is { } alphaStream)
        {
            input += "[0:" + MediaValues.Invariant(alphaStream) + "]alphamerge,";
        }

        if (source.HasAlpha)
        {
            graph.Append(input)
                .Append("format=rgba,split[fg][base];[base]drawbox=c=").Append(color).Append(":replace=1:t=fill[bg];")
                .Append("[bg][fg]overlay=format=auto[flat];");
            input = "[flat]";
        }

        List<string> chain = [];
        if (outputRate is not null && source.Kind == MediaKind.AnimatedImage && source.FrameDurations.Count > 0)
        {
            chain.Add("tpad=stop_mode=clone:stop_duration=" + MediaValues.FormatSeconds(source.FrameDurations[source.FrameDurations.Count - 1]));
        }

        chain.Add(ScaleFilter(target, options.ScaleMode, options.PixelArtScaling, color));
        if (outputRate is not null)
        {
            chain.Add("fps=" + outputRate);
        }

        if (source.IsHdr && ffmpeg.CanToneMapHdr)
        {
            chain.Add(ToneMapChain);
        }

        chain.Add("setsar=1");
        // FFmpeg 9 keeps a full-range source's colour range (yuvj420p) unless the range is converted explicitly.
        chain.Add("scale=out_range=tv");
        chain.Add("format=yuv420p");
        return graph.Append(input).Append(string.Join(",", chain)).Append("[v]").ToString();
    }

    private static string? FrameRateCap(FrameRateLimit limit, double? sourceRate)
    {
        int? cap = limit switch
        {
            FrameRateLimit.Fps30 => 30,
            FrameRateLimit.Fps60 => 60,
            _ => null
        };

        return cap is { } value && sourceRate is { } rate && rate > value + 0.01 ? MediaValues.Invariant(value) : null;
    }

    private static List<string> EncoderArguments(string encoder, int crf, bool animated)
    {
        List<string> arguments = encoder == "libx264"
            ? ["-c:v", "libx264", "-preset", "slow", "-crf", Math.Min(ConversionOptions.MaxCrf, Math.Max(ConversionOptions.MinCrf, crf)).ToString(CultureInfo.InvariantCulture), "-profile:v", "high"]
            : ["-c:v", encoder, "-b:v", "8M"];

        if (animated)
        {
            if (encoder == "libx264")
            {
                arguments.AddRange(["-tune", "animation"]);
            }

            arguments.AddRange(["-bf", "0"]);
        }

        arguments.AddRange(["-pix_fmt", "yuv420p"]);
        return arguments;
    }

    private static long GreatestCommonDivisor(long a, long b)
    {
        while (b != 0)
        {
            (a, b) = (b, a % b);
        }

        return Math.Abs(a);
    }
}
