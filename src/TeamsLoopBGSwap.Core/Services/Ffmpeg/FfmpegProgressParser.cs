using System.Globalization;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Services.Ffmpeg;

public sealed class FfmpegProgressParser(TimeSpan expectedDuration, int? expectedFrames)
{
    private int _frame;
    private long _outTimeMicroseconds;

    public ConversionProgress? Accept(string line)
    {
        var separator = line.IndexOf('=');
        if (separator <= 0)
        {
            return null;
        }

        var key = line.Substring(0, separator).Trim();
        var value = line.Substring(separator + 1).Trim();
        switch (key)
        {
            case "frame" when int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var frame):
                _frame = frame;
                return null;
            case "out_time_us" or "out_time_ms" when long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var microseconds):
                _outTimeMicroseconds = Math.Max(_outTimeMicroseconds, microseconds);
                return null;
            case "progress":
                return Snapshot(value == "end");
            default:
                return null;
        }
    }

    private ConversionProgress Snapshot(bool finished)
    {
        if (finished)
        {
            return new ConversionProgress(1, expectedFrames ?? _frame, expectedFrames);
        }

        var byFrames = expectedFrames is > 0 ? (double)_frame / expectedFrames.Value : 0;
        var byTime = expectedDuration > TimeSpan.Zero ? _outTimeMicroseconds / (expectedDuration.TotalMilliseconds * 1000) : 0;
        var fraction = Math.Min(0.99, Math.Max(0, Math.Max(byFrames, byTime)));
        return new ConversionProgress(fraction, _frame, expectedFrames);
    }
}
