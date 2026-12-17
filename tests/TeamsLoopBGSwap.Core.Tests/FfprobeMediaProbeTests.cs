using System.IO.Abstractions.TestingHelpers;
using NSubstitute;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Models;
using TeamsLoopBGSwap.Core.Services.Media;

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

        var durations = await probe.ProbeFrameDurationsAsync(Ffmpeg, "fast.webp", TestContext.Current.CancellationToken);

        durations.Select(duration => duration.TotalMilliseconds).Should().Equal(100, 100, 100, 60);
    }
}
