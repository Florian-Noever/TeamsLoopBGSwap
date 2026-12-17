using System.IO.Abstractions;
using Microsoft.Extensions.Logging;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Infrastructure;
using TeamsLoopBGSwap.Core.Models;
using TeamsLoopBGSwap.Core.Services.Teams;

namespace TeamsLoopBGSwap.Core.Repositories;

public sealed class TeamsBackgroundRepository(IFileSystem fileSystem, ILogger<TeamsBackgroundRepository> logger) : ITeamsBackgroundRepository
{
    private static readonly TimeSpan ChangeDebounce = TimeSpan.FromMilliseconds(600);
    private readonly object _gate = new();
    private IFileSystemWatcher? _watcher;
    private Timer? _debounceTimer;

    public event EventHandler? Changed;

    public IReadOnlyList<TeamsBackground> GetAll(TeamsInstallation installation)
    {
        if (!fileSystem.Directory.Exists(installation.BackgroundsFolder))
        {
            return [];
        }

        return fileSystem.Directory
            .EnumerateFiles(installation.BackgroundsFolder, "*.mp4", SearchOption.TopDirectoryOnly)
            .Where(path => string.Equals(fileSystem.Path.GetExtension(path), ".mp4", StringComparison.OrdinalIgnoreCase))
            .Select(path => fileSystem.FileInfo.New(path))
            .Select(info => new TeamsBackground(
                info.Name,
                info.FullName,
                BackgroundNameFormatter.ToDisplayName(info.Name),
                info.Length,
                info.LastWriteTimeUtc))
            .OrderBy(background => background.DisplayName, NaturalStringComparer.Instance)
            .ToList();
    }

    public void Watch(TeamsInstallation installation)
    {
        lock (_gate)
        {
            StopWatching();
            if (!fileSystem.Directory.Exists(installation.BackgroundsFolder))
            {
                return;
            }

            try
            {
                var watcher = fileSystem.FileSystemWatcher.New(installation.BackgroundsFolder, "*.mp4");
                watcher.IncludeSubdirectories = false;
                watcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size;
                watcher.Created += OnFolderChanged;
                watcher.Changed += OnFolderChanged;
                watcher.Deleted += OnFolderChanged;
                watcher.Renamed += OnFolderRenamed;
                watcher.Error += OnWatcherError;
                watcher.EnableRaisingEvents = true;
                _watcher = watcher;
            }
            catch (Exception exception) when (exception is IOException or ArgumentException or PlatformNotSupportedException)
            {
                CoreLog.WatcherFailed(logger, exception);
            }
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            StopWatching();
        }
    }

    private void StopWatching()
    {
        _debounceTimer?.Dispose();
        _debounceTimer = null;
        if (_watcher is null)
        {
            return;
        }

        _watcher.EnableRaisingEvents = false;
        _watcher.Created -= OnFolderChanged;
        _watcher.Changed -= OnFolderChanged;
        _watcher.Deleted -= OnFolderChanged;
        _watcher.Renamed -= OnFolderRenamed;
        _watcher.Error -= OnWatcherError;
        _watcher.Dispose();
        _watcher = null;
    }

    private void OnFolderChanged(object sender, FileSystemEventArgs e) => ScheduleChanged();

    private void OnFolderRenamed(object sender, RenamedEventArgs e) => ScheduleChanged();

    private void OnWatcherError(object sender, ErrorEventArgs e) => CoreLog.WatcherFailed(logger, e.GetException());

    private void ScheduleChanged()
    {
        lock (_gate)
        {
            _debounceTimer ??= new Timer(_ => Changed?.Invoke(this, EventArgs.Empty));
            _debounceTimer.Change(ChangeDebounce, Timeout.InfiniteTimeSpan);
        }
    }
}
