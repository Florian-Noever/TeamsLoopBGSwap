using System.IO.Abstractions.TestingHelpers;
using NSubstitute;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Models;
using TeamsLoopBGSwap.Core.Services.Media;
using TeamsLoopBGSwap.Core.Tests.TestSupport;

namespace TeamsLoopBGSwap.Core.Tests;

public sealed class FfprobeMediaProbeTests
{
    private static readonly FfmpegInstallation Ffmpeg = new("ffmpeg", "ffprobe", "9.1", new Version(9, 1), ["libx264"], ["overlay"]);
    private readonly IProcessRunner _processRunner = Substitute.For<IProcessRunner>();

    [Fact]
    public async Task Frame_durations_follow_the_timestamps_ffmpeg_encodes()
    {
        const string WebpWithShortFrames = """
            {"frames": [
              {"best_effort_timestamp_time": "0.000000", "duration_time": "0.010000"},
              {"best_effort_timestamp_time": "0.100000"},
              {"best_effort_timestamp_time": "0.200000", "duration_time": "0.005000"},
              {"best_effort_timestamp_time": "0.300000", "duration_time": "0.060000"}
            ]}
            """;
        _processRunner.RunAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(), Arg.Any<Action<string>?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ProcessResult(0, WebpWithShortFrames, string.Empty)));
        var probe = new FfprobeMediaProbe(_processRunner, new MockFileSystem());

        var durations = await probe.ProbeFrameDurationsAsync(Ffmpeg, "fast.webp", 0, TestContext.Current.CancellationToken);

        durations.Select(duration => duration.TotalMilliseconds).Should().Equal(100, 100, 100, 60);
    }

    [Fact]
    public async Task The_animation_is_read_rather_than_an_avif_cover_image()
    {
        const string AvifWithCoverImage = """
            {"format": {"format_name": "mov,mp4,m4a,3gp,3g2,mj2"},
             "streams": [
               {"index": 0, "codec_type": "video", "codec_name": "av1", "width": 64, "height": 48, "pix_fmt": "yuv420p", "nb_frames": "1"},
               {"index": 1, "codec_type": "video", "codec_name": "av1", "width": 64, "height": 48, "pix_fmt": "yuv420p", "nb_frames": "5", "duration": "1.320000"}
             ]}
            """;
        const string AnimationFrames = """
            {"frames": [
              {"best_effort_timestamp_time": "0.000000"},
              {"best_effort_timestamp_time": "0.020000"},
              {"best_effort_timestamp_time": "0.070000"},
              {"best_effort_timestamp_time": "0.170000"},
              {"best_effort_timestamp_time": "0.320000", "duration_time": "1.000000"}
            ]}
            """;
        var path = TestPaths.Combine("timing.avif");
        _processRunner.RunAsync(Arg.Any<string>(), Arg.Is<IReadOnlyList<string>>(arguments => arguments.Contains("-show_streams")), Arg.Any<Action<string>?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ProcessResult(0, AvifWithCoverImage, string.Empty)));
        _processRunner.RunAsync(Arg.Any<string>(), Arg.Is<IReadOnlyList<string>>(arguments => arguments.SkipWhile(argument => argument != "-select_streams").Skip(1).FirstOrDefault() == "1"), Arg.Any<Action<string>?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ProcessResult(0, AnimationFrames, string.Empty)));
        var probe = new FfprobeMediaProbe(_processRunner, new MockFileSystem(new Dictionary<string, MockFileData> { [path] = new(new byte[1024]) }));

        var info = await probe.ProbeAsync(Ffmpeg, path, TestContext.Current.CancellationToken);

        info.Kind.Should().Be(MediaKind.AnimatedImage);
        info.StreamIndex.Should().Be(1);
        info.AlphaStreamIndex.Should().BeNull();
        info.FrameDurations.Select(duration => duration.TotalMilliseconds).Should().Equal(20, 50, 100, 150, 1000);
    }

    [Fact]
    public async Task Avif_transparency_comes_from_the_matching_alpha_stream()
    {
        const string TransparentAvif = """
            {"format": {"format_name": "mov,mp4,m4a,3gp,3g2,mj2"},
             "streams": [
               {"index": 0, "codec_type": "video", "codec_name": "av1", "width": 64, "height": 48, "pix_fmt": "yuv420p", "nb_frames": "1"},
               {"index": 1, "codec_type": "video", "codec_name": "av1", "width": 64, "height": 48, "pix_fmt": "gray", "nb_frames": "1"},
               {"index": 2, "codec_type": "video", "codec_name": "av1", "width": 64, "height": 48, "pix_fmt": "yuv420p", "nb_frames": "5", "duration": "1.320000"},
               {"index": 3, "codec_type": "video", "codec_name": "av1", "width": 64, "height": 48, "pix_fmt": "gray", "nb_frames": "5", "duration": "1.320000"}
             ]}
            """;
        var path = TestPaths.Combine("alpha.avif");
        _processRunner.RunAsync(Arg.Any<string>(), Arg.Is<IReadOnlyList<string>>(arguments => arguments.Contains("-show_streams")), Arg.Any<Action<string>?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ProcessResult(0, TransparentAvif, string.Empty)));
        _processRunner.RunAsync(Arg.Any<string>(), Arg.Is<IReadOnlyList<string>>(arguments => arguments.Contains("-select_streams")), Arg.Any<Action<string>?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ProcessResult(0, """{"frames": [{"best_effort_timestamp_time": "0.0"}, {"best_effort_timestamp_time": "0.1", "duration_time": "0.1"}]}""", string.Empty)));
        var probe = new FfprobeMediaProbe(_processRunner, new MockFileSystem(new Dictionary<string, MockFileData> { [path] = new(new byte[1024]) }));

        var info = await probe.ProbeAsync(Ffmpeg, path, TestContext.Current.CancellationToken);

        info.StreamIndex.Should().Be(2);
        info.AlphaStreamIndex.Should().Be(3);
        info.HasAlpha.Should().BeTrue();
    }
}
