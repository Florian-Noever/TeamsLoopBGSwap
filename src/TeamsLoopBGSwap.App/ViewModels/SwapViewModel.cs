using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TeamsLoopBGSwap.App.Services;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Models;
using TeamsLoopBGSwap.Core.Services.Media;

namespace TeamsLoopBGSwap.App.ViewModels;

public enum SourceState
{
    Empty,
    Probing,
    Converting,
    Ready,
    NeedsFfmpeg,
    Failed
}

public sealed partial class SwapViewModel : ObservableObject, IDisposable
{
    private static readonly string[] WpfDecodableImages = [".gif", ".png", ".jpg", ".jpeg", ".bmp"];

    private readonly ITeamsLocator _teamsLocator;
    private readonly ITeamsBackgroundRepository _backgroundRepository;
    private readonly IBackupService _backups;
    private readonly IBackgroundSwapService _swap;
    private readonly IFfmpegService _ffmpeg;
    private readonly IMediaPreparationService _preparation;
    private readonly IThumbnailService _thumbnails;
    private readonly IPreviewCopyService _previewCopies;
    private readonly IPreviewAnimationService _previewAnimations;
    private readonly ISettingsService _settings;
    private readonly IFilePickerService _filePicker;
    private readonly IDialogService _dialogs;
    private readonly INotificationService _notifications;
    private readonly IShellService _shell;
    private readonly IUiDispatcher _dispatcher;
    private readonly FfmpegSetupCoordinator _setup;
    private readonly ILogger<SwapViewModel> _logger;

    private TeamsInstallation? _installation;
    private PreparedMedia? _prepared;
    private string? _sourcePath;
    private string? _sourceErrorDetails;
    private ConversionOptions _conversionOptions;
    private string? _backgroundsFolderOverride;
    private CancellationTokenSource? _preparationCancellation;
    private CancellationTokenSource? _targetCancellation;
    private bool _suppressSelectionChange;
    private bool _syncingScaleMode;
    private bool _initialized;

    public SwapViewModel(
        ITeamsLocator teamsLocator,
        ITeamsBackgroundRepository backgroundRepository,
        IBackupService backups,
        IBackgroundSwapService swap,
        IFfmpegService ffmpeg,
        IMediaPreparationService preparation,
        IThumbnailService thumbnails,
        IPreviewCopyService previewCopies,
        IPreviewAnimationService previewAnimations,
        ISettingsService settings,
        IFilePickerService filePicker,
        IDialogService dialogs,
        INotificationService notifications,
        IShellService shell,
        IUiDispatcher dispatcher,
        FfmpegSetupCoordinator setup,
        ILogger<SwapViewModel> logger)
    {
        _teamsLocator = teamsLocator;
        _backgroundRepository = backgroundRepository;
        _backups = backups;
        _swap = swap;
        _ffmpeg = ffmpeg;
        _preparation = preparation;
        _thumbnails = thumbnails;
        _previewCopies = previewCopies;
        _previewAnimations = previewAnimations;
        _settings = settings;
        _filePicker = filePicker;
        _dialogs = dialogs;
        _notifications = notifications;
        _shell = shell;
        _dispatcher = dispatcher;
        _setup = setup;
        _logger = logger;

        _conversionOptions = settings.Current.Conversion;
        _backgroundsFolderOverride = settings.Current.BackgroundsFolderOverride;
        _syncingScaleMode = true;
        ScaleMode = _conversionOptions.ScaleMode;
        _syncingScaleMode = false;
        SourceFacts = [];
        TargetFacts = [];
        TargetStatus = string.Empty;
        BackupSummary = string.Empty;
    }

    public ObservableCollection<TeamsBackgroundItemViewModel> Backgrounds { get; } = [];

    public IReadOnlyList<OptionItem<ScaleMode>> ScaleModes { get; } = OptionLists.ScaleModes;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ApplyCommand), nameof(RestoreSelectedCommand))]
    public partial TeamsBackgroundItemViewModel? SelectedBackground { get; set; }

    [ObservableProperty]
    public partial string? TargetPreviewPath { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<string> TargetFacts { get; set; }

    [ObservableProperty]
    public partial string TargetStatus { get; set; }

    [ObservableProperty]
    public partial bool IsTargetReplaced { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowNoBackgroundsHint))]
    public partial bool IsTeamsFound { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowNoBackgroundsHint))]
    public partial bool HasBackgrounds { get; set; }

    public bool ShowNoBackgroundsHint => IsTeamsFound && !HasBackgrounds;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSourceEmpty), nameof(IsSourceBusy), nameof(IsSourceReady), nameof(SourceNeedsFfmpeg), nameof(HasSourceError), nameof(HasSourceInfo), nameof(ShowSourcePoster), nameof(ConversionTitle), nameof(IsProbing), nameof(ShowSourceVideo), nameof(ShowSourceAnimation))]
    [NotifyCanExecuteChangedFor(nameof(ApplyCommand))]
    public partial SourceState SourceState { get; set; }

    public bool IsSourceEmpty => SourceState == SourceState.Empty;

    public bool IsSourceBusy => SourceState is SourceState.Probing or SourceState.Converting;

    public bool IsProbing => SourceState == SourceState.Probing;

    public bool IsSourceReady => SourceState == SourceState.Ready;

    public bool SourceNeedsFfmpeg => SourceState == SourceState.NeedsFfmpeg;

    public bool HasSourceError => SourceState == SourceState.Failed;

    public bool ShowSourceVideo => IsSourceReady && SourcePreviewAnimation is null;

    public bool ShowSourceAnimation => IsSourceReady && SourcePreviewAnimation is not null;

    public bool HasSourceInfo => SourceState != SourceState.Empty && SourceFileName is not null;

    public bool ShowSourcePoster => SourceState != SourceState.Ready && SourceState != SourceState.Empty && SourcePosterPath is not null;

    public string ConversionTitle => SourceState == SourceState.Probing
        ? "Reading the file…"
        : string.Format(System.Globalization.CultureInfo.CurrentCulture, "Converting for Teams… {0:0}%", ConversionProgress);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSourceInfo))]
    public partial string? SourceFileName { get; set; }

    [ObservableProperty]
    public partial string? SourceKind { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<string> SourceFacts { get; set; }

    [ObservableProperty]
    public partial string? OutputSummary { get; set; }

    [ObservableProperty]
    public partial string? SourcePreviewPath { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSourceVideo), nameof(ShowSourceAnimation))]
    public partial PreviewAnimation? SourcePreviewAnimation { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSourcePoster))]
    public partial string? SourcePosterPath { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConversionTitle))]
    public partial double ConversionProgress { get; set; }

    [ObservableProperty]
    public partial string? ConversionDetail { get; set; }

    [ObservableProperty]
    public partial string? SourceError { get; set; }

    [ObservableProperty]
    public partial bool HasSourceErrorDetails { get; set; }

    [ObservableProperty]
    public partial ScaleMode ScaleMode { get; set; }

    [ObservableProperty]
    public partial string BackupSummary { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RestoreAllCommand))]
    public partial bool HasReplacedBackgrounds { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ApplyText))]
    [NotifyCanExecuteChangedFor(nameof(ApplyCommand), nameof(RestoreSelectedCommand), nameof(RestoreAllCommand))]
    public partial bool IsBusy { get; set; }

    public string ApplyText => IsBusy ? "Working…" : "Apply to Teams";

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        _settings.Changed += OnSettingsChanged;
        _ffmpeg.Changed += OnFfmpegChanged;
        _backgroundRepository.Changed += OnBackgroundsChanged;
        await LoadTeamsAsync();
    }

    public void Dispose()
    {
        _settings.Changed -= OnSettingsChanged;
        _ffmpeg.Changed -= OnFfmpegChanged;
        _backgroundRepository.Changed -= OnBackgroundsChanged;
        _preparationCancellation?.Cancel();
        _preparationCancellation?.Dispose();
        _targetCancellation?.Cancel();
        _targetCancellation?.Dispose();
    }

    partial void OnSelectedBackgroundChanged(TeamsBackgroundItemViewModel? value)
    {
        if (_suppressSelectionChange)
        {
            return;
        }

        if (value is not null)
        {
            _settings.Update(settings => settings with { LastSelectedBackground = value.FileName });
        }

        RunSafely(LoadTargetAsync);
    }

    partial void OnScaleModeChanged(ScaleMode value)
    {
        if (!_syncingScaleMode)
        {
            _settings.Update(settings => settings with { Conversion = settings.Conversion with { ScaleMode = value } });
        }
    }

    [RelayCommand]
    private async Task PickFileAsync()
    {
        var path = _filePicker.PickMediaFile(_settings.Current.LastSourceFolder);
        if (path is not null)
        {
            await LoadSourceAsync(path);
        }
    }

    [RelayCommand]
    private async Task DropFilesAsync(string[]? files)
    {
        var path = files?.FirstOrDefault(File.Exists);
        if (path is not null)
        {
            await LoadSourceAsync(path);
        }
    }

    [RelayCommand]
    private void CancelConversion()
    {
        _preparationCancellation?.Cancel();
        _sourcePath = null;
        _prepared = null;
        SourceFileName = null;
        SourceKind = null;
        SourceFacts = [];
        OutputSummary = null;
        SourcePreviewPath = null;
        SourcePreviewAnimation = null;
        SourcePosterPath = null;
        SourceState = SourceState.Empty;
    }

    [RelayCommand]
    private Task ShowErrorDetailsAsync() =>
        _dialogs.ShowMessageAsync("Conversion details", SourceError ?? string.Empty, _sourceErrorDetails);

    [RelayCommand]
    private Task SetUpFfmpegAsync() => _setup.RunAsync();

    [RelayCommand]
    private async Task RescanAsync()
    {
        await LoadTeamsAsync();
        _notifications.Show("Teams backgrounds rescanned", $"{Backgrounds.Count} animated background(s) found.");
    }

    [RelayCommand]
    private void OpenBackgroundsFolder()
    {
        if (_installation is not null)
        {
            _shell.OpenFolder(_installation.BackgroundsFolder);
        }
    }

    [RelayCommand(CanExecute = nameof(CanApply))]
    private async Task ApplyAsync()
    {
        if (_installation is not { } installation || SelectedBackground is not { } item || _prepared is not { } prepared)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _swap.ApplyAsync(installation, item.Model, prepared);
            AppLog.Applied(_logger, prepared.SourcePath, item.FileName, result.Error);
            if (result.Succeeded)
            {
                _notifications.Show(
                    "Background replaced",
                    $"“{item.DisplayName}” now plays {Path.GetFileName(prepared.SourcePath)}. The original is backed up.",
                    NotificationKind.Success,
                    "Undo",
                    () => RestoreByNameAsync(item.FileName));
            }
            else
            {
                await _dialogs.ShowMessageAsync("The background wasn't replaced", result.Message ?? "Unknown error.");
            }

            await ReloadBackgroundsAsync(item.FileName);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanRestoreSelected))]
    private Task RestoreSelectedAsync() =>
        SelectedBackground is { } item ? RestoreByNameAsync(item.FileName) : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(CanRestoreAll))]
    private async Task RestoreAllAsync()
    {
        if (_installation is not { } installation)
        {
            return;
        }

        var count = Backgrounds.Count(background => background.IsReplaced);
        var confirmed = await _dialogs.ConfirmAsync(
            "Restore all originals?",
            $"{count} Teams background(s) will be put back from your backups. Your own files and the converted videos are not touched.",
            "Restore all");
        if (!confirmed)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _swap.RestoreAllAsync(installation);
            if (result.Succeeded)
            {
                _notifications.Show("All originals restored", "Every replaced background is back to its Teams original.", NotificationKind.Success);
            }
            else
            {
                await _dialogs.ShowMessageAsync("Some originals weren't restored", result.Message ?? "Unknown error.");
            }

            await ReloadBackgroundsAsync(SelectedBackground?.FileName);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanApply() =>
        !IsBusy && SourceState == SourceState.Ready && _prepared is not null && SelectedBackground is not null && _installation is not null;

    private bool CanRestoreSelected() => !IsBusy && SelectedBackground?.IsReplaced == true;

    private bool CanRestoreAll() => !IsBusy && HasReplacedBackgrounds;

    private async Task RestoreByNameAsync(string fileName)
    {
        var item = Backgrounds.FirstOrDefault(background => SameName(background.FileName, fileName));
        if (_installation is not { } installation || item is null)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _swap.RestoreAsync(installation, item.Model);
            if (result.Succeeded)
            {
                _notifications.Show("Original restored", $"“{item.DisplayName}” is back to the Teams original.", NotificationKind.Success);
            }
            else
            {
                await _dialogs.ShowMessageAsync("The original wasn't restored", result.Message ?? "Unknown error.");
            }

            await ReloadBackgroundsAsync(SelectedBackground?.FileName);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadTeamsAsync()
    {
        _installation = _teamsLocator.Locate(_settings.Current.BackgroundsFolderOverride);
        IsTeamsFound = _installation is not null;
        if (_installation is null)
        {
            _suppressSelectionChange = true;
            Backgrounds.Clear();
            SelectedBackground = null;
            _suppressSelectionChange = false;
            HasBackgrounds = false;
            TargetPreviewPath = null;
            TargetFacts = [];
            await RefreshStatesAsync();
            return;
        }

        _backgroundRepository.Watch(_installation);
        await ReloadBackgroundsAsync(_settings.Current.LastSelectedBackground);
    }

    private async Task ReloadBackgroundsAsync(string? preferredFileName)
    {
        if (_installation is not { } installation)
        {
            return;
        }

        var previous = SelectedBackground?.Model;
        var keep = preferredFileName ?? previous?.FileName;
        var current = _backgroundRepository.GetAll(installation);
        var existing = Backgrounds.ToDictionary(item => item.FileName, StringComparer.OrdinalIgnoreCase);

        _suppressSelectionChange = true;
        try
        {
            Backgrounds.Clear();
            foreach (var background in current)
            {
                if (existing.TryGetValue(background.FileName, out var item))
                {
                    item.Model = background;
                }
                else
                {
                    item = new TeamsBackgroundItemViewModel(background);
                }

                Backgrounds.Add(item);
            }

            SelectedBackground = Backgrounds.FirstOrDefault(item => SameName(item.FileName, keep)) ?? Backgrounds.FirstOrDefault();
        }
        finally
        {
            _suppressSelectionChange = false;
        }

        HasBackgrounds = Backgrounds.Count > 0;
        await RefreshStatesAsync();
        if (!Equals(SelectedBackground?.Model, previous))
        {
            await LoadTargetAsync();
        }

        RunSafely(LoadThumbnailsAsync);
    }

    private async Task RefreshStatesAsync()
    {
        if (_installation is { } installation)
        {
            foreach (var item in Backgrounds.ToList())
            {
                try
                {
                    item.State = await _backups.GetStateAsync(installation, item.Model);
                    item.AppliedSourceName = (await _backups.FindAsync(installation, item.FileName))?.AppliedSourceName;
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    AppLog.BackgroundReadFailed(_logger, item.FileName, exception);
                }
            }
        }

        var replaced = Backgrounds.Count(item => item.IsReplaced);
        HasReplacedBackgrounds = replaced > 0;
        BackupSummary = replaced == 0
            ? "Nothing replaced yet. Each original is backed up before its first replacement."
            : $"{replaced} of {Backgrounds.Count} backgrounds replaced · originals backed up";
        UpdateTargetStatus();
        RestoreSelectedCommand.NotifyCanExecuteChanged();
    }

    private void UpdateTargetStatus()
    {
        var item = SelectedBackground;
        IsTargetReplaced = item?.IsReplaced == true;
        TargetStatus = item switch
        {
            null => string.Empty,
            { State: BackgroundState.Replaced } => $"Replaced with {item.AppliedSourceName ?? "your video"}. The original is backed up. Teams' own picker keeps showing the old thumbnail.",
            { State: BackgroundState.ChangedExternally } => "Teams has updated this file since your last swap. Apply again to use your video.",
            _ => "Teams original, not modified. It is backed up automatically before the first replacement."
        };
    }

    private async Task LoadTargetAsync()
    {
        _targetCancellation?.Cancel();
        _targetCancellation?.Dispose();
        var cancellation = _targetCancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        var item = SelectedBackground;
        UpdateTargetStatus();
        if (item is null)
        {
            TargetPreviewPath = null;
            TargetFacts = [];
            return;
        }

        try
        {
            TargetPreviewPath = await _previewCopies.GetPreviewCopyAsync(item.Model.FullPath, token);
            if (_ffmpeg.Current is not { } ffmpeg)
            {
                TargetFacts = [MediaFacts.FileSize(item.Model.SizeBytes)];
                return;
            }

            TargetFacts = MediaFacts.ForTarget(await _preparation.ProbeSourceAsync(ffmpeg, item.Model.FullPath, token));
            if (_prepared is not null)
            {
                var target = await _preparation.GetTargetAsync(ffmpeg, item.Model, token);
                if (target != _prepared.Target)
                {
                    await PrepareSourceAsync();
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or MediaException or Win32Exception)
        {
            AppLog.BackgroundReadFailed(_logger, item.FileName, exception);
            TargetStatus = "This background could not be read: " + exception.Message;
        }
    }

    private async Task LoadThumbnailsAsync()
    {
        if (_ffmpeg.Current is not { } ffmpeg)
        {
            return;
        }

        foreach (var item in Backgrounds.ToList())
        {
            try
            {
                item.ThumbnailPath = await _thumbnails.GetThumbnailAsync(ffmpeg, item.Model.FullPath, TimeSpan.FromSeconds(1));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or Win32Exception)
            {
                AppLog.BackgroundReadFailed(_logger, item.FileName, exception);
            }
        }
    }

    private async Task LoadSourceAsync(string path)
    {
        _sourcePath = path;
        SourceFileName = Path.GetFileName(path);
        _settings.Update(settings => settings with { LastSourceFolder = Path.GetDirectoryName(path) });
        await PrepareSourceAsync();
    }

    private async Task PrepareSourceAsync()
    {
        if (_sourcePath is not { } path)
        {
            return;
        }

        _preparationCancellation?.Cancel();
        _preparationCancellation?.Dispose();
        var cancellation = _preparationCancellation = new CancellationTokenSource();
        var token = cancellation.Token;

        _prepared = null;
        SourcePreviewPath = null;
        SourcePreviewAnimation = null;
        SourceError = null;
        _sourceErrorDetails = null;
        HasSourceErrorDetails = false;
        ConversionProgress = 0;
        ConversionDetail = null;
        OutputSummary = null;

        if (_ffmpeg.Current is not { } ffmpeg)
        {
            SourceKind = "Waiting for FFmpeg";
            SourceFacts = [MediaFacts.FileSize(new FileInfo(path).Length)];
            SourcePosterPath = WpfDecodableImages.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase) ? path : null;
            SourceState = SourceState.NeedsFfmpeg;
            return;
        }

        try
        {
            SourceState = SourceState.Probing;
            var source = await _preparation.ProbeSourceAsync(ffmpeg, path, token);
            SourceKind = MediaFacts.KindLabel(source);
            SourceFacts = MediaFacts.ForSource(source);
            SourcePosterPath = await _thumbnails.GetThumbnailAsync(ffmpeg, path, TimeSpan.Zero, token);
            if (source.Kind == MediaKind.StillImage)
            {
                var isWebp = string.Equals(Path.GetExtension(path), ".webp", StringComparison.OrdinalIgnoreCase);
                Fail(isWebp && !ffmpeg.SupportsAnimatedWebp
                    ? $"Animated WebP needs FFmpeg 9 or later; this PC has {ffmpeg.VersionText}. Update it with “winget upgrade Gyan.FFmpeg”."
                    : "This is a still image. Teams already supports still backgrounds: use “Add new” in Teams' video effects.");
                return;
            }

            var target = SelectedBackground is { } item ? await _preparation.GetTargetAsync(ffmpeg, item.Model, token) : VideoTarget.Default;
            SourceState = SourceState.Converting;
            var options = _settings.Current.Conversion;
            var progress = new Progress<ConversionProgress>(update =>
            {
                if (!token.IsCancellationRequested)
                {
                    ConversionProgress = update.Fraction * 100;
                    ConversionDetail = MediaFacts.ProgressDetail(update, source);
                }
            });

            var prepared = await _preparation.PrepareAsync(ffmpeg, source, target, options, progress, token);
            var animation = await LoadPreviewAnimationAsync(ffmpeg, prepared, token);
            token.ThrowIfCancellationRequested();
            _prepared = prepared;
            OutputSummary = MediaFacts.OutputSummary(prepared, options);
            SourcePreviewAnimation = animation;
            SourcePreviewPath = animation is null ? prepared.OutputPath : null;
            SourceState = SourceState.Ready;
        }
        catch (Exception) when (token.IsCancellationRequested)
        {
        }
        catch (MediaException exception)
        {
            Fail(exception.Message, exception.Details);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or Win32Exception)
        {
            Fail(exception.Message);
        }
        catch (Exception exception)
        {
            AppLog.SourcePreparationFailed(_logger, path, exception);
            Fail("This file could not be prepared because of an unexpected error.", exception.ToString());
        }
    }

    private async Task<PreviewAnimation?> LoadPreviewAnimationAsync(FfmpegInstallation ffmpeg, PreparedMedia prepared, CancellationToken token)
    {
        try
        {
            return await _previewAnimations.LoadAsync(ffmpeg, prepared.Output, token);
        }
        catch (Exception exception) when (exception is IOException or Win32Exception)
        {
            AppLog.PreviewFramesFailed(_logger, prepared.OutputPath, exception);
            return null;
        }
    }

    private void Fail(string message, string? details = null)
    {
        SourceError = message;
        _sourceErrorDetails = details;
        HasSourceErrorDetails = !string.IsNullOrWhiteSpace(details);
        SourceState = SourceState.Failed;
    }

    private void OnSettingsChanged(object? sender, AppSettings settings) => _dispatcher.Post(() =>
    {
        if (ScaleMode != settings.Conversion.ScaleMode)
        {
            _syncingScaleMode = true;
            ScaleMode = settings.Conversion.ScaleMode;
            _syncingScaleMode = false;
        }

        var folderChanged = !string.Equals(_backgroundsFolderOverride, settings.BackgroundsFolderOverride, StringComparison.OrdinalIgnoreCase);
        var conversionChanged = _conversionOptions != settings.Conversion;
        _backgroundsFolderOverride = settings.BackgroundsFolderOverride;
        _conversionOptions = settings.Conversion;

        if (folderChanged)
        {
            RunSafely(LoadTeamsAsync);
        }
        else if (conversionChanged && _sourcePath is not null)
        {
            RunSafely(PrepareSourceAsync);
        }
    });

    private void OnFfmpegChanged(object? sender, EventArgs e) => _dispatcher.Post(() => RunSafely(async () =>
    {
        await LoadTargetAsync();
        await LoadThumbnailsAsync();
        if (_sourcePath is not null && SourceState is SourceState.NeedsFfmpeg or SourceState.Failed)
        {
            await PrepareSourceAsync();
        }
    }));

    private void OnBackgroundsChanged(object? sender, EventArgs e) =>
        _dispatcher.Post(() => RunSafely(() => ReloadBackgroundsAsync(null)));

    private async void RunSafely(Func<Task> work)
    {
        try
        {
            await work();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or MediaException or Win32Exception or InvalidOperationException)
        {
            AppLog.BackgroundTaskFailed(_logger, exception);
        }
    }

    private static bool SameName(string? first, string? second) =>
        string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
}
