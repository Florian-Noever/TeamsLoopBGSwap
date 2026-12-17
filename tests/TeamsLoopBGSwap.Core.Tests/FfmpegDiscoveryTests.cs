using System.IO.Abstractions.TestingHelpers;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Services.Ffmpeg;
using TeamsLoopBGSwap.Core.Tests.TestSupport;

namespace TeamsLoopBGSwap.Core.Tests;

public sealed class FfmpegDiscoveryTests
{
    private const string EncodersOutput = """
        Encoders:
         V..... = Video
         A..... = Audio
         ------
         V....D libx264              libx264 H.264 / AVC / MPEG-4 AVC / MPEG-4 part 10 (codec h264)
         V....D h264_mf              H264 via MediaFoundation (codec h264)
         A....D aac                  AAC (Advanced Audio Coding)
        """;

    private const string FiltersOutput = """
        Filters:
          T.. = Timeline support
          .S. = Slice threading
          A = Audio input/output
          | = Source or sink filter
         TSC zscale            V->V       Apply resizing, colorspace and bit depth conversion.
         ... tonemap           V->V       Conversion to/from different dynamic ranges.
         T.C overlay           VV->V      Overlay a video source on top of the input.
        """;

    private readonly MockFileSystem _fileSystem = new();
    private readonly FakeSystemEnvironment _environment = new(TestPaths.Root);
    private readonly IProcessRunner _processRunner = Substitute.For<IProcessRunner>();

    [Theory]
    [InlineData("ffmpeg version 9.1-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers", "9.1-full_build-www.gyan.dev", "9.1.0")]
    [InlineData("ffmpeg version 6.1.1-3ubuntu5 Copyright (c) 2000-2023 the FFmpeg developers", "6.1.1-3ubuntu5", "6.1.1")]
    [InlineData("ffmpeg version n7.1 Copyright (c) 2000-2024 the FFmpeg developers", "n7.1", "7.1.0")]
    [InlineData("ffmpeg version N-118000-gabc1234-20261120 Copyright (c) 2000-2026", "N-118000-gabc1234-20261120", null)]
    public void Parses_the_ffmpeg_version(string output, string expectedText, string? expectedVersion)
    {
        var (text, version) = FfmpegOutputParser.ParseVersion(output);

        text.Should().Be(expectedText);
        version.Should().Be(expectedVersion is null ? null : Version.Parse(expectedVersion));
    }

    [Fact]
    public void Parses_encoder_and_filter_names()
    {
        FfmpegOutputParser.ParseEncoders(EncodersOutput).Should().BeEquivalentTo(["libx264", "h264_mf", "aac"]);
        FfmpegOutputParser.ParseFilters(FiltersOutput).Should().BeEquivalentTo(["zscale", "tonemap", "overlay"]);
    }

    [Fact]
    public void Candidates_start_with_the_saved_path_then_path_then_winget()
    {
        var tools = TestPaths.Combine("tools");
        _environment.PathDirectories.Add(tools);
        var saved = TestPaths.Combine("custom", "ffmpeg.exe");

        var candidates = CreateLocator().GetCandidatePaths(saved).ToList();

        candidates.Should().StartWith([saved, Path.Combine(tools, "ffmpeg.exe"), Path.Combine(_environment.LocalAppData, "Microsoft", "WinGet", "Links", "ffmpeg.exe")]);
    }

    [Fact]
    public async Task Finds_ffmpeg_installed_by_winget()
    {
        var links = Path.Combine(_environment.LocalAppData, "Microsoft", "WinGet", "Links");
        _fileSystem.AddFile(Path.Combine(links, "ffmpeg.exe"), new MockFileData([1]));
        _fileSystem.AddFile(Path.Combine(links, "ffprobe.exe"), new MockFileData([1]));
        SetUpFfmpegOutput("ffmpeg version 9.1-full_build-www.gyan.dev Copyright (c) 2000-2026 the FFmpeg developers");

        var installation = await CreateLocator().LocateAsync(null, TestContext.Current.CancellationToken);

        installation.Should().NotBeNull();
        installation!.FfmpegPath.Should().Be(Path.Combine(links, "ffmpeg.exe"));
        installation.FfprobePath.Should().Be(Path.Combine(links, "ffprobe.exe"));
        installation.Version.Should().Be(new Version(9, 1, 0));
        installation.H264Encoder.Should().Be("libx264");
        installation.SupportsAnimatedWebp.Should().BeTrue();
        installation.CanToneMapHdr.Should().BeTrue();
    }

    [Fact]
    public async Task Ignores_ffmpeg_without_ffprobe()
    {
        var folder = TestPaths.Combine("lonely");
        _fileSystem.AddFile(Path.Combine(folder, "ffmpeg.exe"), new MockFileData([1]));
        SetUpFfmpegOutput("ffmpeg version 9.1 Copyright");

        var installation = await CreateLocator().InspectAsync(Path.Combine(folder, "ffmpeg.exe"), TestContext.Current.CancellationToken);

        installation.Should().BeNull();
    }

    [Fact]
    public void Older_ffmpeg_cannot_read_animated_webp()
    {
        var installation = new Models.FfmpegInstallation("ffmpeg", "ffprobe", "8.0", new Version(8, 0), ["libx264"], []);

        installation.SupportsAnimatedWebp.Should().BeFalse();
    }

    [Fact]
    public void Progress_uses_frames_and_time_and_finishes_at_one()
    {
        var parser = new FfmpegProgressParser(TimeSpan.FromSeconds(2), 40);

        parser.Accept("frame=10").Should().BeNull();
        parser.Accept("out_time_us=1000000").Should().BeNull();
        parser.Accept("progress=continue")!.Value.Fraction.Should().BeApproximately(0.5, 0.0001);
        parser.Accept("progress=end")!.Value.Fraction.Should().Be(1);
    }

    private FfmpegLocator CreateLocator() => new(_fileSystem, _environment, _processRunner, NullLogger<FfmpegLocator>.Instance);

    private void SetUpFfmpegOutput(string versionLine)
    {
        _processRunner.RunAsync(Arg.Any<string>(), Arg.Is<IReadOnlyList<string>>(arguments => arguments.Contains("-version")), Arg.Any<Action<string>?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ProcessResult(0, versionLine, string.Empty)));
        _processRunner.RunAsync(Arg.Any<string>(), Arg.Is<IReadOnlyList<string>>(arguments => arguments.Contains("-encoders")), Arg.Any<Action<string>?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ProcessResult(0, EncodersOutput, string.Empty)));
        _processRunner.RunAsync(Arg.Any<string>(), Arg.Is<IReadOnlyList<string>>(arguments => arguments.Contains("-filters")), Arg.Any<Action<string>?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ProcessResult(0, FiltersOutput, string.Empty)));
    }
}
