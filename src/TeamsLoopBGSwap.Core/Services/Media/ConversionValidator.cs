using System.Globalization;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Services.Media;

public static class ConversionValidator
{
    private const double FrameToleranceMilliseconds = 2;

    public static IReadOnlyList<string> Validate(ConversionPlan plan, MediaInfo output, IReadOnlyList<TimeSpan> outputFrameDurations)
    {
        var problems = new List<string>();
        if (!string.Equals(output.CodecName, "h264", StringComparison.OrdinalIgnoreCase))
        {
            problems.Add($"Video codec is {output.CodecName}, expected h264.");
        }

        if (output.Width != plan.Target.Width || output.Height != plan.Target.Height)
        {
            problems.Add($"Size is {output.Width} × {output.Height}, expected {plan.Target}.");
        }

        if (output.PixelFormat is { } pixelFormat && !string.Equals(pixelFormat, "yuv420p", StringComparison.OrdinalIgnoreCase))
        {
            problems.Add($"Pixel format is {pixelFormat}, expected yuv420p.");
        }

        if (output.HasAudio)
        {
            problems.Add("The video still has an audio track.");
        }

        if (plan.RequiresExactTiming)
        {
            ValidateFrames(plan, outputFrameDurations, problems);
        }
        else if (plan.ExpectedDuration > TimeSpan.Zero)
        {
            var tolerance = Math.Max(100, plan.ExpectedDuration.TotalMilliseconds * 0.02);
            if (Math.Abs((output.Duration - plan.ExpectedDuration).TotalMilliseconds) > tolerance)
            {
                problems.Add(string.Format(CultureInfo.InvariantCulture, "Duration is {0:0.000} s, expected {1:0.000} s.", output.Duration.TotalSeconds, plan.ExpectedDuration.TotalSeconds));
            }
        }

        return problems;
    }

    private static void ValidateFrames(ConversionPlan plan, IReadOnlyList<TimeSpan> actual, List<string> problems)
    {
        var expected = plan.ExpectedFrameDurations;
        if (actual.Count != expected.Count)
        {
            problems.Add($"The video has {actual.Count} frames, expected {expected.Count}.");
            return;
        }

        for (var index = 0; index < expected.Count; index++)
        {
            var difference = Math.Abs((actual[index] - expected[index]).TotalMilliseconds);
            if (difference > FrameToleranceMilliseconds)
            {
                problems.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    "Frame {0} lasts {1:0.#} ms, expected {2:0.#} ms.",
                    index + 1,
                    actual[index].TotalMilliseconds,
                    expected[index].TotalMilliseconds));
                return;
            }
        }
    }
}
