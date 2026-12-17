using System.IO.Abstractions.TestingHelpers;
using Microsoft.Extensions.Logging.Abstractions;
using TeamsLoopBGSwap.Core.Infrastructure;
using TeamsLoopBGSwap.Core.Models;
using TeamsLoopBGSwap.Core.Repositories;
using TeamsLoopBGSwap.Core.Services.Settings;
using TeamsLoopBGSwap.Core.Tests.TestSupport;

namespace TeamsLoopBGSwap.Core.Tests;

public sealed class SettingsTests
{
    private readonly MockFileSystem _fileSystem = new();
    private readonly AppPaths _paths = new(TestPaths.Combine("AppData", "TeamsLoopBGSwap"));

    private JsonSettingsRepository CreateRepository() => new(_fileSystem, _paths, NullLogger<JsonSettingsRepository>.Instance);

    [Fact]
    public void Settings_survive_a_round_trip()
    {
        var settings = new AppSettings
        {
            Theme = ThemePreference.Dark,
            FfmpegPath = TestPaths.Combine("ffmpeg", "ffmpeg.exe"),
            Conversion = new ConversionOptions { ScaleMode = ScaleMode.Fit, Crf = 18, BackgroundFill = BackgroundFill.White }
        };

        CreateRepository().Save(settings);

        CreateRepository().Load().Should().Be(settings);
        _fileSystem.File.ReadAllText(_paths.SettingsFile).Should().Contain("\"Fit\"");
    }

    [Fact]
    public void Damaged_settings_fall_back_to_defaults()
    {
        _fileSystem.AddFile(_paths.SettingsFile, new MockFileData("{ not json"));

        CreateRepository().Load().Should().Be(new AppSettings());
    }

    [Fact]
    public void Updates_are_saved_and_announced_once()
    {
        var service = new SettingsService(CreateRepository());
        var announcements = 0;
        service.Changed += (_, _) => announcements++;

        service.Update(settings => settings with { Theme = ThemePreference.Light });
        service.Update(settings => settings with { Theme = ThemePreference.Light });

        announcements.Should().Be(1);
        CreateRepository().Load().Theme.Should().Be(ThemePreference.Light);
    }
}
