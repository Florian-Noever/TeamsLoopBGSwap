using System.IO.Abstractions;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Infrastructure;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Repositories;

public sealed class JsonBackupRepository(IFileSystem fileSystem, IAppPaths paths, ILogger<JsonBackupRepository> logger) : IBackupRepository, IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<IReadOnlyList<BackupEntry>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return Read().Entries;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<BackupEntry?> FindAsync(string packageFamilyName, string fileName, CancellationToken cancellationToken = default)
    {
        var entries = await GetAllAsync(cancellationToken).ConfigureAwait(false);
        return entries.FirstOrDefault(entry => Matches(entry, packageFamilyName, fileName));
    }

    public async Task UpsertAsync(BackupEntry entry, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var manifest = Read();
            List<BackupEntry> entries = [.. manifest.Entries.Where(existing => !Matches(existing, entry.PackageFamilyName, entry.FileName)), entry];
            var json = JsonSerializer.Serialize(manifest with { Entries = entries }, CoreJsonContext.Default.BackupManifest);
            AtomicFile.WriteAllText(fileSystem, paths.BackupManifestFile, json);
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose() => _gate.Dispose();

    private static bool Matches(BackupEntry entry, string packageFamilyName, string fileName) =>
        string.Equals(entry.PackageFamilyName, packageFamilyName, StringComparison.OrdinalIgnoreCase)
        && string.Equals(entry.FileName, fileName, StringComparison.OrdinalIgnoreCase);

    private BackupManifest Read()
    {
        var path = paths.BackupManifestFile;
        if (!fileSystem.File.Exists(path))
        {
            return new BackupManifest();
        }

        try
        {
            return JsonSerializer.Deserialize(fileSystem.File.ReadAllText(path), CoreJsonContext.Default.BackupManifest) ?? new BackupManifest();
        }
        catch (JsonException exception)
        {
            CoreLog.StoreReadFailed(logger, path, exception);
            var corruptCopy = path + ".corrupt";
            fileSystem.File.Copy(path, corruptCopy, overwrite: true);
            return new BackupManifest();
        }
    }
}

public sealed record BackupManifest
{
    public int Version { get; init; } = 1;

    public List<BackupEntry> Entries { get; init; } = [];
}
