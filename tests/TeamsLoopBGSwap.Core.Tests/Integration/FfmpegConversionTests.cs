using System.IO.Abstractions;
using Microsoft.Extensions.Logging.Abstractions;
using TeamsLoopBGSwap.Core.Infrastructure;
using TeamsLoopBGSwap.Core.Models;
using TeamsLoopBGSwap.Core.Services.Ffmpeg;
using TeamsLoopBGSwap.Core.Services.Media;

namespace TeamsLoopBGSwap.Core.Tests.Integration;

public sealed class FfmpegConversionTests : IDisposable
{
    private static readonly Lazy<FfmpegInstallation?> InstalledFfmpeg = new(LocateFfmpeg);
    private static readonly VideoTarget SmallTarget = new(320, 180);

    private readonly string _workFolder = Path.Combine(Path.GetTempPath(), "tlbs-tests", Guid.NewGuid().ToString("N"));
    private readonly FileSystem _fileSystem = new();
    private readonly CliProcessRunner _runner = new();
    private readonly FfprobeMediaProbe _probe;
    private readonly FfmpegMediaConverter _converter;
    private readonly ConversionPlanner _planner = new();

    public FfmpegConversionTests()
    {
        _probe = new FfprobeMediaProbe(_runner, _fileSystem);
        _converter = new FfmpegMediaConverter(_runner, _probe, _fileSystem, NullLogger<FfmpegMediaConverter>.Instance);
        Directory.CreateDirectory(_workFolder);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Gif_frame_timing_is_kept_exactly()
    {
        var ffmpeg = RequireFfmpeg();
        var source = await _probe.ProbeAsync(ffmpeg, Asset("timing.gif"), Token);

        source.Kind.Should().Be(MediaKind.AnimatedImage);
        source.HasAlpha.Should().BeTrue();
        Milliseconds(source.FrameDurations).Should().Equal(20, 50, 100, 150, 1000);

        var output = await ConvertAsync(ffmpeg, source, new ConversionOptions());
        var presented = await _probe.ProbePresentedFrameDurationsAsync(ffmpeg, output.FilePath, Token);

        Milliseconds(presented).Should().Equal(20, 50, 100, 150, 1000);
        output.CodecName.Should().Be("h264");
        output.Width.Should().Be(320);
        output.Height.Should().Be(180);
        output.Duration.TotalMilliseconds.Should().BeApproximately(1320, 2);
    }

    [Fact]
    public async Task Apng_frame_timing_is_kept_exactly()
    {
        var ffmpeg = RequireFfmpeg();
        var source = await _probe.ProbeAsync(ffmpeg, Asset("timing.png"), Token);

        source.Kind.Should().Be(MediaKind.AnimatedImage);
        Milliseconds(source.FrameDurations).Should().Equal(40, 80, 120, 500);

        var output = await ConvertAsync(ffmpeg, source, new ConversionOptions { ScaleMode = ScaleMode.Fit });
        var presented = await _probe.ProbePresentedFrameDurationsAsync(ffmpeg, output.FilePath, Token);

        Milliseconds(presented).Should().Equal(40, 80, 120, 500);
    }

    [Fact]
    public async Task Animated_webp_frame_timing_is_kept_exactly()
    {
        var ffmpeg = RequireFfmpeg();
        Assert.SkipUnless(ffmpeg.Version is { Major: >= 9 }, $"FFmpeg {ffmpeg.VersionText} cannot decode animated WebP (needs 9.0 or later).");
        var source = await _probe.ProbeAsync(ffmpeg, Asset("timing.webp"), Token);

        var output = await ConvertAsync(ffmpeg, source, new ConversionOptions());
        var presented = await _probe.ProbePresentedFrameDurationsAsync(ffmpeg, output.FilePath, Token);

        Milliseconds(presented).Should().Equal(60, 120, 240);
    }

    [Fact]
    public async Task Animated_avif_frame_timing_is_kept_exactly()
    {
        var ffmpeg = RequireFfmpeg();
        var source = await _probe.ProbeAsync(ffmpeg, Asset("timing.avif"), Token);

        source.Kind.Should().Be(MediaKind.AnimatedImage);
        Milliseconds(source.FrameDurations).Should().Equal(20, 50, 100, 150, 1000);

        var output = await ConvertAsync(ffmpeg, source, new ConversionOptions());
        var presented = await _probe.ProbePresentedFrameDurationsAsync(ffmpeg, output.FilePath, Token);

        Milliseconds(presented).Should().Equal(20, 50, 100, 150, 1000);
    }

    [Fact]
    public async Task Transparent_avif_areas_get_the_background_colour()
    {
        var ffmpeg = RequireFfmpeg();
        var source = await _probe.ProbeAsync(ffmpeg, Asset("alpha.avif"), Token);

        source.HasAlpha.Should().BeTrue();
        source.AlphaStreamIndex.Should().NotBeNull();
        Milliseconds(source.FrameDurations).Should().Equal(20, 50, 100, 150, 1000);

        var output = await ConvertAsync(ffmpeg, source, new ConversionOptions { BackgroundFill = BackgroundFill.White });
        var presented = await _probe.ProbePresentedFrameDurationsAsync(ffmpeg, output.FilePath, Token);
        var corner = await FirstPixelAsync(ffmpeg, output.FilePath);

        Milliseconds(presented).Should().Equal(20, 50, 100, 150, 1000);
        corner.Should().AllSatisfy(channel => channel.Should().BeGreaterThan(240));
    }

    [Fact]
    public async Task Webp_frames_of_10_ms_or_less_are_shown_for_100_ms_like_in_browsers()
    {
        var ffmpeg = RequireFfmpeg();
        Assert.SkipUnless(ffmpeg.Version is { Major: >= 9 }, $"FFmpeg {ffmpeg.VersionText} cannot decode animated WebP (needs 9.0 or later).");
        var source = await _probe.ProbeAsync(ffmpeg, Asset("fast.webp"), Token);

        Milliseconds(source.FrameDurations).Should().Equal(100, 100, 100, 60);

        var output = await ConvertAsync(ffmpeg, source, new ConversionOptions());
        var presented = await _probe.ProbePresentedFrameDurationsAsync(ffmpeg, output.FilePath, Token);

        Milliseconds(presented).Should().Equal(100, 100, 100, 60);
    }

    [Fact]
    public async Task Preview_frames_are_decoded_from_the_converted_video_with_their_exact_durations()
    {
        var ffmpeg = RequireFfmpeg();
        var source = await _probe.ProbeAsync(ffmpeg, Asset("timing.gif"), Token);
        var output = await ConvertAsync(ffmpeg, source, new ConversionOptions());
        var service = new FfmpegPreviewAnimationService(_runner, _probe, NullLogger<FfmpegPreviewAnimationService>.Instance);

        var animation = await service.LoadAsync(ffmpeg, output, Token);

        animation.Should().NotBeNull();
        animation!.Width.Should().Be(320);
        animation.Height.Should().Be(180);
        animation.Frames.Should().HaveCount(5).And.AllSatisfy(frame => frame.Length.Should().Be(320 * 180 * 4));
        animation.Frames.Select(Convert.ToBase64String).Distinct().Should().HaveCount(5);
        Milliseconds(animation.Durations).Should().Equal(20, 50, 100, 150, 1000);
        animation.Length.TotalMilliseconds.Should().BeApproximately(1320, 2);
    }

    [Fact]
    public async Task Constant_timing_produces_an_evenly_paced_video_of_the_same_length()
    {
        var ffmpeg = RequireFfmpeg();
        var source = await _probe.ProbeAsync(ffmpeg, Asset("timing.gif"), Token);

        var output = await ConvertAsync(ffmpeg, source, new ConversionOptions { FrameTiming = FrameTiming.Constant });
        var presented = await _probe.ProbePresentedFrameDurationsAsync(ffmpeg, output.FilePath, Token);

        output.Duration.TotalMilliseconds.Should().BeApproximately(1320, 40);
        presented.Take(presented.Count - 1).Select(duration => Math.Round(duration.TotalMilliseconds)).Distinct().Should().ContainSingle();
    }

    [Fact]
    public async Task Videos_are_scaled_capped_to_30_fps_and_silenced()
    {
        var ffmpeg = RequireFfmpeg();
        var source = await _probe.ProbeAsync(ffmpeg, Asset("clip60.mp4"), Token);

        source.Kind.Should().Be(MediaKind.Video);
        source.HasAudio.Should().BeTrue();
        source.FrameRate.Should().BeApproximately(60, 0.01);

        var output = await ConvertAsync(ffmpeg, source, new ConversionOptions());

        output.HasAudio.Should().BeFalse();
        output.FrameRate.Should().BeApproximately(30, 0.01);
        output.Width.Should().Be(320);
        output.Duration.TotalMilliseconds.Should().BeApproximately(1000, 50);
    }

    [Fact]
    public async Task Full_range_videos_come_out_in_limited_range()
    {
        var ffmpeg = RequireFfmpeg();
        var source = await _probe.ProbeAsync(ffmpeg, Asset("fullrange.mp4"), Token);

        var output = await ConvertAsync(ffmpeg, source, new ConversionOptions());

        output.PixelFormat.Should().Be("yuv420p");
    }

    [Fact]
    public async Task Still_images_are_recognised()
    {
        var ffmpeg = RequireFfmpeg();

        var source = await _probe.ProbeAsync(ffmpeg, Asset("still.png"), Token);

        source.Kind.Should().Be(MediaKind.StillImage);
    }

    [Fact]
    public async Task Thumbnails_and_preview_copies_are_created()
    {
        var ffmpeg = RequireFfmpeg();
        var paths = new AppPaths(_workFolder);
        var thumbnails = new FfmpegThumbnailService(_runner, _fileSystem, paths, NullLogger<FfmpegThumbnailService>.Instance);
        var copies = new PreviewCopyService(_fileSystem, paths, NullLogger<PreviewCopyService>.Instance);

        var thumbnail = await thumbnails.GetThumbnailAsync(ffmpeg, Asset("clip60.mp4"), TimeSpan.FromSeconds(1), Token);
        var copy = await copies.GetPreviewCopyAsync(Asset("clip60.mp4"), Token);

        thumbnail.Should().NotBeNull();
        File.Exists(thumbnail).Should().BeTrue();
        File.ReadAllBytes(copy).Should().Equal(File.ReadAllBytes(Asset("clip60.mp4")));
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_workFolder, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private static FfmpegInstallation? LocateFfmpeg() =>
        new FfmpegLocator(new FileSystem(), new SystemEnvironment(), new CliProcessRunner(), NullLogger<FfmpegLocator>.Instance)
            .LocateAsync(null).GetAwaiter().GetResult();

    private static FfmpegInstallation RequireFfmpeg()
    {
        var installation = InstalledFfmpeg.Value;
        Assert.SkipWhen(installation is null, "FFmpeg is not installed, so the conversion tests are skipped.");
        return installation!;
    }

    private static string Asset(string name) => Path.Combine(AppContext.BaseDirectory, "Assets", name);

    private static int[] Milliseconds(IEnumerable<TimeSpan> durations) =>
        [.. durations.Select(duration => (int)Math.Round(duration.TotalMilliseconds))];

    private async Task<byte[]> FirstPixelAsync(FfmpegInstallation ffmpeg, string videoPath)
    {
        using var frames = new FrameCollectorStream(3, 1);
        await _runner.RunToStreamAsync(ffmpeg.FfmpegPath, ["-v", "error", "-i", videoPath, "-frames:v", "1", "-vf", "format=rgb24,crop=1:1:0:0", "-f", "rawvideo", "-pix_fmt", "rgb24", "pipe:1"], frames, Token);
        return frames.Frames.Single();
    }

    private async Task<MediaInfo> ConvertAsync(FfmpegInstallation ffmpeg, MediaInfo source, ConversionOptions options)
    {
        var plan = _planner.Plan(source, SmallTarget, options, ffmpeg);
        var outputPath = Path.Combine(_workFolder, Guid.NewGuid().ToString("N") + ".mp4");
        return await _converter.ConvertAsync(ffmpeg, source.FilePath, plan, outputPath, cancellationToken: Token);
    }
}
