using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TeamsLoopBGSwap.App.Services;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.App.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject, IDisposable
{
    private readonly IFfmpegService _ffmpeg;
    private readonly ISettingsService _settings;
    private readonly IAppThemeService _theme;
    private readonly IUiDispatcher _dispatcher;

    public MainWindowViewModel(
        SwapViewModel swap,
        SettingsViewModel settingsPage,
        FfmpegSetupCoordinator setup,
        IFfmpegService ffmpeg,
        ISettingsService settings,
        IAppThemeService theme,
        IUiDispatcher dispatcher)
    {
        Swap = swap;
        SettingsPage = settingsPage;
        Setup = setup;
        _ffmpeg = ffmpeg;
        _settings = settings;
        _theme = theme;
        _dispatcher = dispatcher;
        CurrentPage = swap;
        ffmpeg.Changed += OnFfmpegChanged;
    }

    public SwapViewModel Swap { get; }

    public SettingsViewModel SettingsPage { get; }

    public FfmpegSetupCoordinator Setup { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSettingsOpen))]
    public partial ObservableObject CurrentPage { get; set; }

    public bool IsSettingsOpen => ReferenceEquals(CurrentPage, SettingsPage);

    [ObservableProperty]
    public partial bool IsFfmpegMissing { get; set; }

    public async Task InitializeAsync()
    {
        await _ffmpeg.RefreshAsync();
        IsFfmpegMissing = _ffmpeg.Current is null;
        await Swap.InitializeAsync();
    }

    public void Dispose() => _ffmpeg.Changed -= OnFfmpegChanged;

    [RelayCommand]
    private void OpenSettings() => CurrentPage = SettingsPage;

    [RelayCommand]
    private void GoBack() => CurrentPage = Swap;

    [RelayCommand]
    private void ToggleTheme() =>
        _settings.Update(settings => settings with { Theme = _theme.IsDark ? ThemePreference.Light : ThemePreference.Dark });

    [RelayCommand]
    private Task SetUpFfmpegAsync() => Setup.RunAsync();

    private void OnFfmpegChanged(object? sender, EventArgs e) =>
        _dispatcher.Post(() => IsFfmpegMissing = _ffmpeg.Current is null);
}
