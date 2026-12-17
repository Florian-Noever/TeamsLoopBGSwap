using System.IO.Abstractions.TestingHelpers;
using Microsoft.Extensions.Logging.Abstractions;
using TeamsLoopBGSwap.Core.Models;
using TeamsLoopBGSwap.Core.Repositories;
using TeamsLoopBGSwap.Core.Services.Teams;
using TeamsLoopBGSwap.Core.Tests.TestSupport;

namespace TeamsLoopBGSwap.Core.Tests;

public sealed class TeamsLocatorTests
{
    private readonly MockFileSystem _fileSystem = new();
    private readonly FakeSystemEnvironment _environment = new(TestPaths.Root);

    private string Packages => Path.Combine(_environment.LocalAppData, "Packages");

    [Fact]
    public void Finds_teams_packages_that_have_a_backgrounds_folder()
    {
        var backgrounds = BackgroundsFolder("MSTeams_8wekyb3d8bbwe");
        _fileSystem.AddFile(Path.Combine(backgrounds, "feelingDreamy2Animated_v=0.1.mp4"), new MockFileData([1]));
        _fileSystem.AddDirectory(Path.Combine(Packages, "MSTeams_other"));
        _fileSystem.AddDirectory(BackgroundsFolder("Microsoft.Other_123"));

        var installations = new TeamsLocator(_fileSystem, _environment).FindInstallations();

        installations.Should().ContainSingle()
            .Which.Should().Be(new TeamsInstallation("MSTeams_8wekyb3d8bbwe", Path.Combine(Packages, "MSTeams_8wekyb3d8bbwe"), backgrounds));
    }

    [Fact]
    public void Returns_null_when_teams_is_not_installed() =>
        new TeamsLocator(_fileSystem, _environment).Locate(null).Should().BeNull();

    [Fact]
    public void Uses_an_existing_override_folder_and_keeps_its_package_name()
    {
        var custom = TestPaths.Combine("Profiles", "MSTeams_abcd1234", "Backgrounds");
        _fileSystem.AddDirectory(custom);
        _fileSystem.AddDirectory(BackgroundsFolder("MSTeams_8wekyb3d8bbwe"));

        var installation = new TeamsLocator(_fileSystem, _environment).Locate(custom);

        installation.Should().NotBeNull();
        installation!.PackageFamilyName.Should().Be("MSTeams_abcd1234");
        installation.BackgroundsFolder.Should().Be(custom);
    }

    [Fact]
    public void Lists_only_top_level_mp4_files_in_natural_order()
    {
        var backgrounds = BackgroundsFolder("MSTeams_8wekyb3d8bbwe");
        _fileSystem.AddFile(Path.Combine(backgrounds, "feelingDreamy10Animated_v=0.1.mp4"), new MockFileData(new byte[10]));
        _fileSystem.AddFile(Path.Combine(backgrounds, "feelingDreamy2Animated_v=0.1.mp4"), new MockFileData(new byte[20]));
        _fileSystem.AddFile(Path.Combine(backgrounds, "Uploads", "custom.mp4"), new MockFileData([1]));
        _fileSystem.AddFile(Path.Combine(backgrounds, "notes.txt"), new MockFileData("x"));
        var installation = new TeamsLocator(_fileSystem, _environment).Locate(null)!;
        using var repository = new TeamsBackgroundRepository(_fileSystem, NullLogger<TeamsBackgroundRepository>.Instance);

        var backgroundsFound = repository.GetAll(installation);

        backgroundsFound.Select(background => background.DisplayName).Should().Equal("Feeling dreamy 2", "Feeling dreamy 10");
        backgroundsFound[0].SizeBytes.Should().Be(20);
        backgroundsFound[0].FileName.Should().Be("feelingDreamy2Animated_v=0.1.mp4");
    }

    private string BackgroundsFolder(string package) =>
        Path.Combine(Packages, package, "LocalCache", "Microsoft", "MSTeams", "Backgrounds");
}
