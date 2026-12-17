using TeamsLoopBGSwap.Core.Models;
using TeamsLoopBGSwap.Core.Services.Media;

namespace TeamsLoopBGSwap.Core.Tests;

public sealed class ConversionPlannerTests
{
    private static readonly FfmpegInstallation Ffmpeg = new("ffmpeg", "ffprobe", "9.1", new Version(9, 1), ["libx264", "h264_mf", "aac"], ["zscale", "tonemap", "overlay"]);
    private static readonly TimeSpan[] GifDelays = [Ms(20), Ms(50), Ms(100), Ms(150), Ms(1000)];
    private readonly ConversionPlanner _planner = new();

    [Fact]
    public void Animated_images_keep_every_frame_duration()
    {
        var plan = _planner.Plan(AnimatedGif(), VideoTarget.Default, new ConversionOptions(), Ffmpeg);

        plan.Arguments.Should().ContainInConsecutiveOrder("-fps_mode", "passthrough");
        plan.Arguments.Should().ContainInConsecutiveOrder("-enc_time_base", "1:1000");
        plan.Arguments.Should().ContainInConsecutiveOrder("-bf", "0");
        plan.Arguments.Should().ContainInConsecutiveOrder("-frames:v", "5");
        plan.Arguments.Should().ContainInConsecutiveOrder("-tune", "animation");
        plan.Arguments.Should().ContainInConsecutiveOrder("-an", "-sn", "-dn");
        plan.RequiresExactTiming.Should().BeTrue();
        plan.ExpectedFrameDurations.Should().Equal(GifDelays);
        plan.ExpectedDuration.Should().Be(Ms(1320));
        plan.Encoder.Should().Be("libx264");
    }

    [Fact]
    public void Transparent_pixels_are_flattened_onto_the_background_colour()
    {
        var graph = FilterGraph(_planner.Plan(AnimatedGif(), VideoTarget.Default, new ConversionOptions { BackgroundFill = BackgroundFill.White }, Ffmpeg));

        graph.Should().StartWith("[0:0]format=rgba,split[fg][base];[base]drawbox=c=white:replace=1:t=fill[bg];[bg][fg]overlay=format=auto[flat];[flat]");
        graph.Should().EndWith("setsar=1,scale=out_range=tv,format=yuv420p[v]");
    }

    [Fact]
    public void The_probed_stream_is_converted_rather_than_the_first_one() =>
        FilterGraph(_planner.Plan(AnimatedGif() with { StreamIndex = 1 }, VideoTarget.Default, new ConversionOptions(), Ffmpeg))
            .Should().StartWith("[0:1]");

    [Fact]
    public void A_separate_alpha_stream_is_merged_before_flattening() =>
        FilterGraph(_planner.Plan(AnimatedGif() with { StreamIndex = 2, AlphaStreamIndex = 3 }, VideoTarget.Default, new ConversionOptions(), Ffmpeg))
            .Should().StartWith("[0:2][0:3]alphamerge,format=rgba,split[fg][base];");

    [Fact]
    public void Opaque_sources_are_not_flattened() =>
        FilterGraph(_planner.Plan(AnimatedGif(hasAlpha: false), VideoTarget.Default, new ConversionOptions(), Ffmpeg))
            .Should().StartWith("[0:0]scale=").And.NotContain("overlay");

    [Theory]
    [InlineData(ScaleMode.Fill, false, "scale=1920:1080:force_original_aspect_ratio=increase:force_divisible_by=2:flags=lanczos,crop=1920:1080")]
    [InlineData(ScaleMode.Fit, false, "scale=1920:1080:force_original_aspect_ratio=decrease:force_divisible_by=2:flags=lanczos,pad=1920:1080:(ow-iw)/2:(oh-ih)/2:color=black")]
    [InlineData(ScaleMode.Stretch, true, "scale=1920:1080:flags=neighbor")]
    public void Builds_the_scale_filter_for_each_mode(ScaleMode mode, bool pixelArt, string expected) =>
        ConversionPlanner.ScaleFilter(VideoTarget.Default, mode, pixelArt, "black").Should().Be(expected);

    [Fact]
    public void Constant_timing_uses_a_fixed_frame_rate()
    {
        var plan = _planner.Plan(AnimatedGif(), VideoTarget.Default, new ConversionOptions { FrameTiming = FrameTiming.Constant }, Ffmpeg);

        plan.Arguments.Should().ContainInConsecutiveOrder("-fps_mode", "cfr");
        plan.Arguments.Should().ContainInConsecutiveOrder("-t", "1.32");
        plan.Arguments.Should().NotContain("-enc_time_base");
        FilterGraph(plan).Should().Contain("[flat]tpad=stop_mode=clone:stop_duration=1,scale=").And.Contain(",fps=60,");
        plan.RequiresExactTiming.Should().BeFalse();
    }

    [Theory]
    [InlineData(new[] { 100, 100 }, "10")]
    [InlineData(new[] { 40, 80 }, "25")]
    [InlineData(new[] { 2000 }, "10")]
    [InlineData(new[] { 30, 60 }, "100/3")]
    [InlineData(new[] { 20, 50, 150, 1000 }, "60")]
    public void Constant_frame_rate_is_exact_when_possible(int[] delays, string expected) =>
        ConversionPlanner.ConstantFrameRate([.. delays.Select(delay => Ms(delay))]).Should().Be(expected);

    [Fact]
    public void Fast_videos_are_capped_and_lose_their_audio()
    {
        var plan = _planner.Plan(Video(59.94), VideoTarget.Default, new ConversionOptions(), Ffmpeg);

        FilterGraph(plan).Should().Contain(",fps=30,");
        plan.Arguments.Should().ContainInConsecutiveOrder("-fps_mode", "cfr");
        plan.Arguments.Should().Contain("-an").And.NotContain("-tune").And.NotContain("-bf");
    }

    [Fact]
    public void Videos_keep_their_timing_when_not_capped()
    {
        var plan = _planner.Plan(Video(59.94), VideoTarget.Default, new ConversionOptions { FrameRateLimit = FrameRateLimit.Original }, Ffmpeg);

        FilterGraph(plan).Should().NotContain("fps=");
        plan.Arguments.Should().ContainInConsecutiveOrder("-fps_mode", "passthrough");
        plan.Arguments.Should().ContainInConsecutiveOrder("-enc_time_base", "demux");
    }

    [Fact]
    public void Hdr_videos_are_tone_mapped_when_ffmpeg_can() =>
        FilterGraph(_planner.Plan(Video(30) with { IsHdr = true }, VideoTarget.Default, new ConversionOptions(), Ffmpeg))
            .Should().Contain("tonemap=tonemap=hable");

    [Fact]
    public void Still_images_are_rejected()
    {
        var still = AnimatedGif() with { Kind = MediaKind.StillImage, FrameDurations = [Ms(100)] };

        var act = () => _planner.Plan(still, VideoTarget.Default, new ConversionOptions(), Ffmpeg);

        act.Should().Throw<MediaConversionException>().WithMessage("*still image*");
    }

    [Fact]
    public void Media_foundation_is_used_when_libx264_is_missing()
    {
        var plan = _planner.Plan(AnimatedGif(), VideoTarget.Default, new ConversionOptions(), Ffmpeg with { Encoders = ["h264_mf"] });

        plan.Arguments.Should().ContainInConsecutiveOrder("-c:v", "h264_mf", "-b:v", "8M");
        plan.Arguments.Should().NotContain("-tune");
    }

    [Fact]
    public void Fails_without_any_h264_encoder()
    {
        var act = () => _planner.Plan(AnimatedGif(), VideoTarget.Default, new ConversionOptions(), Ffmpeg with { Encoders = ["aac"] });

        act.Should().Throw<MediaConversionException>().WithMessage("*H.264 encoder*");
    }

    [Fact]
    public void Validator_accepts_matching_output()
    {
        var plan = _planner.Plan(AnimatedGif(), new VideoTarget(320, 180), new ConversionOptions(), Ffmpeg);

        ConversionValidator.Validate(plan, Output(320, 180), GifDelays).Should().BeEmpty();
    }

    [Fact]
    public void Validator_reports_a_shortened_last_frame()
    {
        var plan = _planner.Plan(AnimatedGif(), new VideoTarget(320, 180), new ConversionOptions(), Ffmpeg);

        var problems = ConversionValidator.Validate(plan, Output(320, 180), [Ms(20), Ms(50), Ms(100), Ms(150), Ms(10)]);

        problems.Should().ContainSingle().Which.Should().Be("Frame 5 lasts 10 ms, expected 1000 ms.");
    }

    [Fact]
    public void Validator_reports_size_and_audio_problems()
    {
        var plan = _planner.Plan(AnimatedGif(), new VideoTarget(320, 180), new ConversionOptions(), Ffmpeg);

        var problems = ConversionValidator.Validate(plan, Output(640, 360) with { HasAudio = true }, GifDelays);

        problems.Should().HaveCount(2);
    }

    private static string FilterGraph(ConversionPlan plan) =>
        plan.Arguments[plan.Arguments.ToList().IndexOf("-filter_complex") + 1];

    private static TimeSpan Ms(int milliseconds) => TimeSpan.FromMilliseconds(milliseconds);

    private static MediaInfo AnimatedGif(bool hasAlpha = true) => new()
    {
        FilePath = "retro-sunset.gif",
        Kind = MediaKind.AnimatedImage,
        FormatName = "gif",
        CodecName = "gif",
        Width = 480,
        Height = 360,
        Duration = Ms(1320),
        FrameCount = GifDelays.Length,
        FrameDurations = GifDelays,
        HasAlpha = hasAlpha
    };

    private static MediaInfo Video(double frameRate) => new()
    {
        FilePath = "aurora-night.mov",
        Kind = MediaKind.Video,
        FormatName = "mov,mp4,m4a,3gp,3g2,mj2",
        CodecName = "hevc",
        Width = 3840,
        Height = 2160,
        Duration = TimeSpan.FromSeconds(14),
        FrameRate = frameRate,
        HasAudio = true
    };

    private static MediaInfo Output(int width, int height) => new()
    {
        FilePath = "out.mp4",
        Kind = MediaKind.Video,
        FormatName = "mov,mp4,m4a,3gp,3g2,mj2",
        CodecName = "h264",
        Width = width,
        Height = height,
        Duration = Ms(1320),
        PixelFormat = "yuv420p"
    };
}
