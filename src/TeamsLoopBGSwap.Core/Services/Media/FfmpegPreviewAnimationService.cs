using System.Globalization;
using Microsoft.Extensions.Logging;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Infrastructure;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Services.Media;

public sealed class FfmpegPreviewAnimationService(
    IProcessRunner processRunner,
    IMediaProbe probe,
    ILogger<FfmpegPreviewAnimationService> logger) : IPreviewAnimationService
{
    public const long MemoryBudgetBytes = 160L * 1024 * 1024;
    public const int PreferredWidth = 640;
    public const int MinimumWidth = 320;

    public async Task<PreviewAnimation?> LoadAsync(FfmpegInstallation ffmpeg, MediaInfo video, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<TimeSpan> durations;
        try
        {
            durations = await probe.ProbePresentedFrameDurationsAsync(ffmpeg, video.FilePath, cancellationToken).ConfigureAwait(false);
        }
        catch (MediaException exception)
        {
            CoreLog.PreviewFramesFailed(logger, video.FilePath, exception.Message);
            return null;
        }

        if (ChooseSize(durations.Count, video.Width, video.Height) is not { } size)
        {
            CoreLog.PreviewFramesTooMany(logger, video.FilePath, durations.Count);
            return null;
        }

        using var frames = new FrameCollectorStream(size.Width * size.Height * PreviewAnimation.BytesPerPixel, durations.Count);
        var result = await processRunner.RunToStreamAsync(
            ffmpeg.FfmpegPath,
            [
                "-hide_banner", "-nostdin", "-v", "error", "-i", video.FilePath,
                "-map", "0:v:0",
                "-vf", string.Format(CultureInfo.InvariantCulture, "scale={0}:{1}:flags=area", size.Width, size.Height),
                "-fps_mode", "passthrough",
                "-frames:v", durations.Count.ToString(CultureInfo.InvariantCulture),
                "-f", "rawvideo", "-pix_fmt", "bgra", "pipe:1"
            ],
            frames,
            cancellationToken).ConfigureAwait(false);

        if (result.ExitCode != 0 || frames.Frames.Count != durations.Count)
        {
            var error = result.ExitCode != 0
                ? result.StandardError.Trim()
                : string.Format(CultureInfo.InvariantCulture, "decoded {0} of {1} frames", frames.Frames.Count, durations.Count);
            CoreLog.PreviewFramesFailed(logger, video.FilePath, error);
            return null;
        }

        return new PreviewAnimation(size.Width, size.Height, frames.Frames, WithoutEmptyDurations(durations));
    }

    public static (int Width, int Height)? ChooseSize(int frameCount, int videoWidth, int videoHeight)
    {
        if (frameCount <= 0 || videoWidth <= 0 || videoHeight <= 0)
        {
            return null;
        }

        var aspect = (double)videoHeight / videoWidth;
        var width = Math.Min(PreferredWidth, videoWidth);
        var bytes = (long)frameCount * FrameBytes(width, aspect);
        if (bytes > MemoryBudgetBytes)
        {
            width = (int)(width * Math.Sqrt((double)MemoryBudgetBytes / bytes));
        }

        return width >= Math.Min(MinimumWidth, videoWidth) ? (width, HeightFor(width, aspect)) : null;
    }

    private static long FrameBytes(int width, double aspect) => (long)width * HeightFor(width, aspect) * PreviewAnimation.BytesPerPixel;

    private static int HeightFor(int width, double aspect) => Math.Max(1, (int)(width * aspect));

    private static List<TimeSpan> WithoutEmptyDurations(IReadOnlyList<TimeSpan> durations)
    {
        var result = new List<TimeSpan>(durations.Count);
        foreach (var duration in durations)
        {
            result.Add(duration > TimeSpan.Zero ? duration : result.Count > 0 ? result[result.Count - 1] : TimeSpan.FromMilliseconds(100));
        }

        return result;
    }
}
