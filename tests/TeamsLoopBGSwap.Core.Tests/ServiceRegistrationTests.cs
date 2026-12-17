using Microsoft.Extensions.DependencyInjection;
using TeamsLoopBGSwap.Core.Abstractions;

namespace TeamsLoopBGSwap.Core.Tests;

public sealed class ServiceRegistrationTests
{
    [Fact]
    public void Every_core_service_can_be_built()
    {
        var services = new ServiceCollection().AddLogging().AddTeamsLoopBGSwapCore();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        provider.GetRequiredService<IPreviewAnimationService>().Should().NotBeNull();
        provider.GetRequiredService<IMediaPreparationService>().Should().NotBeNull();
    }
}
