using System.IO.Abstractions;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Infrastructure;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Repositories;

public sealed class JsonSettingsRepository(IFileSystem fileSystem, IAppPaths paths, ILogger<JsonSettingsRepository> logger) : ISettingsRepository
{
    public AppSettings Load()
    {
        var path = paths.SettingsFile;
        if (!fileSystem.File.Exists(path))
        {
            return new AppSettings();
        }

        try
        {
            var json = fileSystem.File.ReadAllText(path);
            return JsonSerializer.Deserialize(json, CoreJsonContext.Default.AppSettings) ?? new AppSettings();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            CoreLog.StoreReadFailed(logger, path, exception);
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        var json = JsonSerializer.Serialize(settings, CoreJsonContext.Default.AppSettings);
        AtomicFile.WriteAllText(fileSystem, paths.SettingsFile, json);
    }
}
