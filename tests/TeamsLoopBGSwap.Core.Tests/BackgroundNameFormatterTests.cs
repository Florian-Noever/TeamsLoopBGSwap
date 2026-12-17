using TeamsLoopBGSwap.Core.Infrastructure;
using TeamsLoopBGSwap.Core.Services.Teams;

namespace TeamsLoopBGSwap.Core.Tests;

public sealed class BackgroundNameFormatterTests
{
    [Theory]
    [InlineData("feelingDreamy2Animated_v=0.1.mp4", "Feeling dreamy 2")]
    [InlineData("feelingDreamy4Animated_v=0.1.mp4", "Feeling dreamy 4")]
    [InlineData("cozyCabinAnimated.mp4", "Cozy cabin")]
    [InlineData("ocean_waves-v2.mp4", "Ocean waves")]
    [InlineData("inanimateObjects.mp4", "Inanimate objects")]
    [InlineData("Animated.mp4", "Animated")]
    [InlineData("background.mp4", "Background")]
    public void Builds_a_readable_name_from_the_file_name(string fileName, string expected) =>
        BackgroundNameFormatter.ToDisplayName(fileName).Should().Be(expected);

    [Fact]
    public void Natural_sort_orders_numbers_by_value()
    {
        string[] names = ["Feeling dreamy 10", "Feeling dreamy 2", "Feeling dreamy 1", "feeling dreamy 3"];

        names.OrderBy(name => name, NaturalStringComparer.Instance)
            .Should().Equal("Feeling dreamy 1", "Feeling dreamy 2", "feeling dreamy 3", "Feeling dreamy 10");
    }
}
