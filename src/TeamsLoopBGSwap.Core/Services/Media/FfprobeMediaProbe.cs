using System.IO.Abstractions;
using System.Text.Json;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Infrastructure;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Services.Media;

public sealed class FfprobeMediaProbe(IProcessRunner processRunner, IFileSystem fileSystem) : IMediaProbe
{
    private static readonly HashSet<string> ImageFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        "gif", "apng", "webp", "webp_anim", "webp_pipe", "image2", "png_pipe", "jpegxl_anim", "jpegxl_pipe", "jpeg_pipe", "bmp_pipe", "tiff_pipe"
    };

    private static readonly HashSet<string> ImageCodecs = new(StringComparer.OrdinalIgnoreCase) { "gif", "apng", "webp", "png", "jpegxl" };

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase) { ".gif", ".png", ".apng", ".webp", ".avif", ".avifs", ".jxl" };

    private static readonly HashSet<string> AlphaPixelFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        "rgba", "bgra", "argb", "abgr", "ya8", "ya16le", "ya16be", "rgba64le", "rgba64be", "bgra64le", "bgra64be", "pal8"
    };

    private static readonly HashSet<string> HdrTransfers = new(StringComparer.OrdinalIgnoreCase) { "smpte2084", "arib-std-b67" };

    public async Task<MediaInfo> ProbeAsync(FfmpegInstallation ffmpeg, string path, CancellationToken cancellationToken = default)
    {
        var fullPath = fileSystem.Path.GetFullPath(path);
        var output = await RunFfprobeAsync(
            ffmpeg,
            ["-v", "error", "-print_format", "json", "-show_format", "-show_streams", fullPath],
            cancellationToken).ConfigureAwait(false);

        // Newer FFmpeg shows an animated AVIF's cover image as a one-frame stream ahead of the animation itself.
        var video = output.Streams
            .Where(stream => stream.CodecType == "video" && stream.Disposition?.AttachedPic != 1)
            .OrderByDescending(stream => MediaValues.ParseInt(stream.NbFrames) ?? 0)
            .ThenByDescending(stream => MediaValues.ParseSeconds(stream.Duration) ?? TimeSpan.Zero)
            .FirstOrDefault()
            ?? throw new MediaProbeException($"“{fileSystem.Path.GetFileName(fullPath)}” has no video or image stream.");

        var formatName = output.Format?.FormatName ?? string.Empty;
        var isImage = IsImage(formatName, video.CodecName, fullPath);
        var alpha = isImage ? FindAlphaStream(output.Streams, video) : null;
        var frameDurations = isImage
            ? await ProbeFrameDurationsAsync(ffmpeg, fullPath, video.Index, cancellationToken).ConfigureAwait(false)
            : [];

        var kind = !isImage ? MediaKind.Video : frameDurations.Count > 1 ? MediaKind.AnimatedImage : MediaKind.StillImage;
        var duration = frameDurations.Count > 0
            ? MediaValues.Sum(frameDurations)
            : MediaValues.ParseSeconds(output.Format?.Duration) ?? MediaValues.ParseSeconds(video.Duration) ?? TimeSpan.Zero;

        return new MediaInfo
        {
            FilePath = fullPath,
            Kind = kind,
            StreamIndex = video.Index,
            AlphaStreamIndex = alpha?.Index,
            FormatName = formatName,
            CodecName = video.CodecName ?? "unknown",
            Width = video.Width ?? 0,
            Height = video.Height ?? 0,
            Duration = duration,
            SizeBytes = fileSystem.FileInfo.New(fullPath).Length,
            PixelFormat = video.PixFmt,
            FrameRate = MediaValues.ParseRate(video.AvgFrameRate) ?? MediaValues.ParseRate(video.RFrameRate),
            FrameCount = isImage ? frameDurations.Count : MediaValues.ParseInt(video.NbFrames),
            FrameDurations = frameDurations,
            HasAlpha = alpha is not null || HasAlpha(video.PixFmt),
            HasAudio = output.Streams.Any(stream => stream.CodecType == "audio"),
            IsHdr = video.ColorTransfer is { } transfer && HdrTransfers.Contains(transfer)
        };
    }

    public async Task<IReadOnlyList<TimeSpan>> ProbeFrameDurationsAsync(FfmpegInstallation ffmpeg, string path, int streamIndex, CancellationToken cancellationToken = default)
    {
        var output = await RunFfprobeAsync(
            ffmpeg,
            ["-v", "error", "-select_streams", MediaValues.Invariant(streamIndex), "-show_entries", "frame=best_effort_timestamp_time,pts_time,duration_time,pkt_duration_time", "-print_format", "json", path],
            cancellationToken).ConfigureAwait(false);

        var frames = output.Frames;
        var timestamps = frames
            .Select(frame => MediaValues.ParseSeconds(frame.BestEffortTimestampTime) ?? MediaValues.ParseSeconds(frame.PtsTime))
            .ToList();

        var durations = new List<TimeSpan>(frames.Count);
        for (var index = 0; index < frames.Count; index++)
        {
            // Timestamps first: the WebP decoder reports raw frame durations, but ffmpeg encodes the demuxer's timestamps, which show frames of 10 ms or less for 100 ms like browsers do.
            var reported = MediaValues.ParseSeconds(frames[index].DurationTime) ?? MediaValues.ParseSeconds(frames[index].PktDurationTime);
            if (index + 1 < frames.Count && timestamps[index] is { } current && timestamps[index + 1] is { } next && next > current)
            {
                durations.Add(next - current);
            }
            else if (reported is { } duration && duration > TimeSpan.Zero)
            {
                durations.Add(duration);
            }
            else
            {
                durations.Add(durations.Count > 0 ? durations[durations.Count - 1] : TimeSpan.FromMilliseconds(100));
            }
        }

        return durations;
    }

    public async Task<IReadOnlyList<TimeSpan>> ProbePresentedFrameDurationsAsync(FfmpegInstallation ffmpeg, string path, CancellationToken cancellationToken = default)
    {
        var output = await RunFfprobeAsync(
            ffmpeg,
            ["-v", "error", "-select_streams", "v:0", "-show_entries", "stream=duration:frame=best_effort_timestamp_time,pts_time", "-print_format", "json", path],
            cancellationToken).ConfigureAwait(false);

        var timestamps = output.Frames
            .Select(frame => MediaValues.ParseSeconds(frame.BestEffortTimestampTime) ?? MediaValues.ParseSeconds(frame.PtsTime))
            .Where(timestamp => timestamp is not null)
            .Select(timestamp => timestamp!.Value)
            .OrderBy(timestamp => timestamp)
            .ToList();

        var durations = new List<TimeSpan>(timestamps.Count);
        for (var index = 0; index + 1 < timestamps.Count; index++)
        {
            durations.Add(timestamps[index + 1] - timestamps[index]);
        }

        if (timestamps.Count > 0)
        {
            var last = timestamps[timestamps.Count - 1];
            var end = MediaValues.ParseSeconds(output.Streams.FirstOrDefault()?.Duration);
            durations.Add(end is { } streamEnd && streamEnd > last ? streamEnd - last : TimeSpan.Zero);
        }

        return durations;
    }

    // AVIF keeps transparency in a separate gray stream that has the same frames as the color stream.
    private static FfprobeStream? FindAlphaStream(IEnumerable<FfprobeStream> streams, FfprobeStream color) =>
        streams.FirstOrDefault(stream =>
            stream != color
            && stream.CodecType == "video"
            && stream.PixFmt is { } pixelFormat && pixelFormat.StartsWith("gray", StringComparison.OrdinalIgnoreCase)
            && stream.NbFrames == color.NbFrames
            && stream.Width == color.Width
            && stream.Height == color.Height);

    private static bool IsImage(string formatName, string? codecName, string path) =>
        formatName.Split(',').Any(ImageFormats.Contains)
        || formatName.EndsWith("_pipe", StringComparison.OrdinalIgnoreCase)
        || (codecName is not null && ImageCodecs.Contains(codecName))
        || ImageExtensions.Contains(Path.GetExtension(path));

    private static bool HasAlpha(string? pixelFormat) =>
        pixelFormat is not null
        && (AlphaPixelFormats.Contains(pixelFormat)
            || pixelFormat.StartsWith("yuva", StringComparison.OrdinalIgnoreCase)
            || pixelFormat.StartsWith("gbrap", StringComparison.OrdinalIgnoreCase));

    private async Task<FfprobeOutput> RunFfprobeAsync(FfmpegInstallation ffmpeg, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var result = await processRunner.RunAsync(ffmpeg.FfprobePath, arguments, cancellationToken: cancellationToken).ConfigureAwait(false);
        if (result.ExitCode != 0)
        {
            throw new MediaProbeException("FFprobe could not read this file. It may be damaged or in an unsupported format.", result.StandardError.Trim());
        }

        try
        {
            return JsonSerializer.Deserialize(result.StandardOutput, FfprobeJsonContext.Default.FfprobeOutput) ?? new FfprobeOutput();
        }
        catch (JsonException exception)
        {
            throw new MediaProbeException("FFprobe returned output that could not be read.", exception);
        }
    }
}
