using TeamsLoopBGSwap.Core.Infrastructure;
using TeamsLoopBGSwap.Core.Models;
using TeamsLoopBGSwap.Core.Services.Media;

namespace TeamsLoopBGSwap.Core.Tests;

public sealed class PreviewAnimationTests
{
    private static readonly PreviewAnimation GifTiming = Animation(20, 50, 100, 150, 1000);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(19, 0)]
    [InlineData(20, 1)]
    [InlineData(69, 1)]
    [InlineData(70, 2)]
    [InlineData(320, 4)]
    [InlineData(1319, 4)]
    public void Each_frame_is_shown_for_its_own_duration(int milliseconds, int expectedFrame) =>
        GifTiming.FrameIndexAt(Ms(milliseconds)).Should().Be(expectedFrame);

    [Theory]
    [InlineData(1320, 0)]
    [InlineData(1340, 1)]
    [InlineData(13200 + 75, 2)]
    public void The_animation_starts_over_right_after_its_last_frame(int milliseconds, int expectedFrame) =>
        GifTiming.FrameIndexAt(Ms(milliseconds)).Should().Be(expectedFrame);

    [Fact]
    public void The_loop_length_is_the_sum_of_all_frame_durations() =>
        GifTiming.Length.Should().Be(Ms(1320));

    [Fact]
    public void A_frame_without_a_duration_does_not_stall_the_animation()
    {
        var animation = Animation(40, 0, 40);

        animation.FrameIndexAt(Ms(39)).Should().Be(0);
        animation.FrameIndexAt(Ms(41)).Should().Be(2);
        animation.FrameIndexAt(Ms(81)).Should().Be(0);
    }

    [Fact]
    public void Every_frame_needs_a_duration()
    {
        var create = () => new PreviewAnimation(2, 2, [new byte[16]], [Ms(10), Ms(20)]);

        create.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Short_animations_are_previewed_at_640_pixels_wide() =>
        FfmpegPreviewAnimationService.ChooseSize(100, 1920, 1080).Should().Be((640, 360));

    [Fact]
    public void Small_videos_are_not_upscaled_for_the_preview() =>
        FfmpegPreviewAnimationService.ChooseSize(30, 320, 180).Should().Be((320, 180));

    [Fact]
    public void Longer_animations_are_previewed_smaller_to_stay_within_the_memory_budget()
    {
        var size = FfmpegPreviewAnimationService.ChooseSize(600, 1920, 1080);

        size.Should().NotBeNull();
        size!.Value.Width.Should().BeInRange(FfmpegPreviewAnimationService.MinimumWidth, 639);
        (600L * size.Value.Width * size.Value.Height * PreviewAnimation.BytesPerPixel).Should().BeLessThanOrEqualTo(FfmpegPreviewAnimationService.MemoryBudgetBytes);
    }

    [Fact]
    public void Very_long_videos_keep_the_video_player() =>
        FfmpegPreviewAnimationService.ChooseSize(1800, 1920, 1080).Should().BeNull();

    [Fact]
    public void Frames_are_collected_across_partial_writes()
    {
        using var stream = new FrameCollectorStream(frameSize: 4, maxFrames: 2);

        stream.Write([1, 2, 3], 0, 3);
        stream.Write([4, 5, 6, 7, 8, 9, 10], 0, 7);

        stream.Frames.Should().HaveCount(2);
        stream.Frames[0].Should().Equal(1, 2, 3, 4);
        stream.Frames[1].Should().Equal(5, 6, 7, 8);
    }

    [Fact]
    public void An_incomplete_last_frame_is_not_counted()
    {
        using var stream = new FrameCollectorStream(frameSize: 4, maxFrames: 3);

        stream.Write([1, 2, 3, 4, 5, 6], 0, 6);

        stream.Frames.Should().ContainSingle();
    }

    private static PreviewAnimation Animation(params int[] milliseconds) =>
        new(2, 2, [.. milliseconds.Select(_ => new byte[16])], [.. milliseconds.Select(Ms)]);

    private static TimeSpan Ms(int milliseconds) => TimeSpan.FromMilliseconds(milliseconds);
}
