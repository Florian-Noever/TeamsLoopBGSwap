using System.IO.Abstractions.TestingHelpers;
using Microsoft.Extensions.Logging.Abstractions;
using TeamsLoopBGSwap.Core.Infrastructure;
using TeamsLoopBGSwap.Core.Models;
using TeamsLoopBGSwap.Core.Repositories;
using TeamsLoopBGSwap.Core.Services.Backups;
using TeamsLoopBGSwap.Core.Tests.TestSupport;

namespace TeamsLoopBGSwap.Core.Tests;

public sealed class BackgroundSwapServiceTests
{
    private const string FileName = "feelingDreamy2Animated_v=0.1.mp4";
    private static readonly byte[] Original = Bytes(1, 64);
    private static readonly byte[] FirstConversion = Bytes(2, 80);
    private static readonly byte[] SecondConversion = Bytes(3, 96);
    private static readonly byte[] TeamsUpdate = Bytes(4, 72);

    private readonly MockFileSystem _fileSystem = new();
    private readonly AppPaths _paths = new(TestPaths.Combine("AppData", "TeamsLoopBGSwap"));
    private readonly TeamsInstallation _installation;
    private readonly TeamsBackground _background;
    private readonly BackupService _backups;
    private readonly BackgroundSwapService _swap;

    public BackgroundSwapServiceTests()
    {
        var package = TestPaths.Combine("Packages", "MSTeams_8wekyb3d8bbwe");
        var folder = Path.Combine(package, "LocalCache", "Microsoft", "MSTeams", "Backgrounds");
        _installation = new TeamsInstallation("MSTeams_8wekyb3d8bbwe", package, folder);
        _background = new TeamsBackground(FileName, Path.Combine(folder, FileName), "Feeling dreamy 2", Original.Length, DateTime.UtcNow);
        _fileSystem.AddFile(_background.FullPath, new MockFileData(Original));

        var hasher = new Sha256FileHasher(_fileSystem);
        var repository = new JsonBackupRepository(_fileSystem, _paths, NullLogger<JsonBackupRepository>.Instance);
        _backups = new BackupService(_fileSystem, _paths, repository, hasher, TimeProvider.System, NullLogger<BackupService>.Instance);
        _swap = new BackgroundSwapService(_fileSystem, _backups, new SafeFileWriter(_fileSystem, NullLogger<SafeFileWriter>.Instance), hasher);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string BackupFile => Path.Combine(_paths.BackupsFolder, _installation.PackageFamilyName, FileName);

    [Fact]
    public async Task Apply_backs_up_the_original_then_replaces_the_teams_file()
    {
        var result = await _swap.ApplyAsync(_installation, _background, Prepared(FirstConversion), Token);

        result.Succeeded.Should().BeTrue(result.Message);
        _fileSystem.File.ReadAllBytes(_background.FullPath).Should().Equal(FirstConversion);
        _fileSystem.File.ReadAllBytes(BackupFile).Should().Equal(Original);
        (await _backups.GetStateAsync(_installation, _background, Token)).Should().Be(BackgroundState.Replaced);
        var entry = await _backups.FindAsync(_installation, FileName, Token);
        entry!.AppliedSourceName.Should().Be("retro-sunset.gif");
    }

    [Fact]
    public async Task Restore_puts_the_original_back()
    {
        await _swap.ApplyAsync(_installation, _background, Prepared(FirstConversion), Token);

        var result = await _swap.RestoreAsync(_installation, _background, Token);

        result.Succeeded.Should().BeTrue(result.Message);
        _fileSystem.File.ReadAllBytes(_background.FullPath).Should().Equal(Original);
        (await _backups.GetStateAsync(_installation, _background, Token)).Should().Be(BackgroundState.Original);
        (await _backups.GetAppliedAsync(_installation, Token)).Should().BeEmpty();
    }

    [Fact]
    public async Task Applying_again_keeps_the_first_backup()
    {
        await _swap.ApplyAsync(_installation, _background, Prepared(FirstConversion), Token);

        var result = await _swap.ApplyAsync(_installation, _background, Prepared(SecondConversion), Token);

        result.Succeeded.Should().BeTrue(result.Message);
        _fileSystem.File.ReadAllBytes(_background.FullPath).Should().Equal(SecondConversion);
        _fileSystem.File.ReadAllBytes(BackupFile).Should().Equal(Original);
    }

    [Fact]
    public async Task A_file_updated_by_teams_becomes_the_new_original()
    {
        await _swap.ApplyAsync(_installation, _background, Prepared(FirstConversion), Token);
        _fileSystem.File.WriteAllBytes(_background.FullPath, TeamsUpdate);

        (await _backups.GetStateAsync(_installation, _background, Token)).Should().Be(BackgroundState.ChangedExternally);
        var result = await _swap.ApplyAsync(_installation, _background, Prepared(SecondConversion), Token);

        result.Succeeded.Should().BeTrue(result.Message);
        _fileSystem.File.ReadAllBytes(BackupFile).Should().Equal(TeamsUpdate);
        _fileSystem.Directory.GetFiles(Path.GetDirectoryName(BackupFile)!, "*.bak").Should().ContainSingle()
            .Which.Should().Match(path => _fileSystem.File.ReadAllBytes(path).SequenceEqual(Original));
    }

    [Fact]
    public async Task Restore_all_restores_every_replaced_background()
    {
        var second = new TeamsBackground("feelingDreamy4Animated_v=0.1.mp4", Path.Combine(_installation.BackgroundsFolder, "feelingDreamy4Animated_v=0.1.mp4"), "Feeling dreamy 4", 10, DateTime.UtcNow);
        _fileSystem.AddFile(second.FullPath, new MockFileData(Bytes(9, 10)));
        await _swap.ApplyAsync(_installation, _background, Prepared(FirstConversion), Token);
        await _swap.ApplyAsync(_installation, second, Prepared(SecondConversion), Token);

        var result = await _swap.RestoreAllAsync(_installation, Token);

        result.Succeeded.Should().BeTrue(result.Message);
        _fileSystem.File.ReadAllBytes(_background.FullPath).Should().Equal(Original);
        _fileSystem.File.ReadAllBytes(second.FullPath).Should().Equal(Bytes(9, 10));
    }

    [Fact]
    public async Task Restore_without_a_backup_explains_why()
    {
        var result = await _swap.RestoreAsync(_installation, _background, Token);

        result.Error.Should().Be(SwapError.NoBackup);
        _fileSystem.File.ReadAllBytes(_background.FullPath).Should().Equal(Original);
    }

    [Fact]
    public async Task Apply_without_the_converted_file_changes_nothing()
    {
        var prepared = Prepared(FirstConversion);
        _fileSystem.File.Delete(prepared.OutputPath);

        var result = await _swap.ApplyAsync(_installation, _background, prepared, Token);

        result.Error.Should().Be(SwapError.NotFound);
        _fileSystem.File.ReadAllBytes(_background.FullPath).Should().Equal(Original);
        _fileSystem.File.Exists(BackupFile).Should().BeFalse();
    }

    [Fact]
    public async Task The_manifest_is_shared_by_new_repository_instances()
    {
        await _swap.ApplyAsync(_installation, _background, Prepared(FirstConversion), Token);

        var reloaded = new JsonBackupRepository(_fileSystem, _paths, NullLogger<JsonBackupRepository>.Instance);
        var entries = await reloaded.GetAllAsync(Token);

        entries.Should().ContainSingle().Which.IsApplied.Should().BeTrue();
    }

    private PreparedMedia Prepared(byte[] content)
    {
        var output = Path.Combine(_paths.ConvertedCacheFolder, $"{content[0]}.mp4");
        _fileSystem.AddFile(output, new MockFileData(content));
        var info = new MediaInfo
        {
            FilePath = output,
            Kind = MediaKind.Video,
            FormatName = "mov,mp4,m4a,3gp,3g2,mj2",
            CodecName = "h264",
            Width = 1920,
            Height = 1080,
            Duration = TimeSpan.FromSeconds(1)
        };
        return new PreparedMedia(TestPaths.Combine("Videos", "retro-sunset.gif"), info, output, info, VideoTarget.Default);
    }

    private static byte[] Bytes(byte value, int length) => Enumerable.Repeat(value, length).ToArray();
}
