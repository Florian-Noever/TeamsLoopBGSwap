using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TeamsLoopBGSwap.App.Services;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.App.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject, IDisposable
{
    private readonly ISettingsService _settings;
    private readonly IFfmpegService _ffmpeg;
    private readonly FfmpegSetupCoordinator _setup;
    private readonly IFilePickerService _filePicker;
    private readonly IShellService _shell;
    private readonly IAppPaths _paths;
    private readonly ITeamsLocator _teamsLocator;
    private readonly IUiDispatcher _dispatcher;
    private bool _syncing;

    public SettingsViewModel(
        ISettingsService settings,
        IFfmpegService ffmpeg,
        FfmpegSetupCoordinator setup,
        IFilePickerService filePicker,
        IShellService shell,
        IAppPaths paths,
        ITeamsLocator teamsLocator,
        IUiDispatcher dispatcher,
        SwapViewModel swap)
    {
        _settings = settings;
        _ffmpeg = ffmpeg;
        _setup = setup;
        _filePicker = filePicker;
        _shell = shell;
        _paths = paths;
        _teamsLocator = teamsLocator;
        _dispatcher = dispatcher;
        Swap = swap;
        Setup = setup;
        FfmpegStatus = string.Empty;
        FfmpegPath = string.Empty;
        FfmpegCapabilities = string.Empty;
        TeamsFolder = string.Empty;
        TeamsFolderHint = string.Empty;

        LoadFrom(settings.Current);
        UpdateFfmpeg();
        settings.Changed += OnSettingsChanged;
        ffmpeg.Changed += OnFfmpegChanged;
    }

    public SwapViewModel Swap { get; }

    public FfmpegSetupCoordinator Setup { get; }

    public IReadOnlyList<OptionItem<ThemePreference>> Themes { get; } = OptionLists.Themes;

    public IReadOnlyList<OptionItem<ScaleMode>> ScaleModes { get; } = OptionLists.ScaleModes;

    public IReadOnlyList<OptionItem<FrameTiming>> FrameTimings { get; } = OptionLists.FrameTimings;

    public IReadOnlyList<OptionItem<BackgroundFill>> BackgroundFills { get; } = OptionLists.BackgroundFills;

    public IReadOnlyList<OptionItem<FrameRateLimit>> FrameRateLimits { get; } = OptionLists.FrameRateLimits;

    public static double MinimumCrf => ConversionOptions.MinCrf;

    public static double MaximumCrf => ConversionOptions.MaxCrf;

    public string BackupsFolder => _paths.BackupsFolder;

    public string Version { get; } = ReadVersion();

    [ObservableProperty]
    public partial ThemePreference Theme { get; set; }

    [ObservableProperty]
    public partial ScaleMode ScaleMode { get; set; }

    [ObservableProperty]
    public partial FrameTiming FrameTiming { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CrfText))]
    public partial int Crf { get; set; }

    [ObservableProperty]
    public partial BackgroundFill BackgroundFill { get; set; }

    [ObservableProperty]
    public partial FrameRateLimit FrameRateLimit { get; set; }

    [ObservableProperty]
    public partial bool PixelArtScaling { get; set; }

    public string CrfText => "CRF " + Crf.ToString(System.Globalization.CultureInfo.CurrentCulture);

    [ObservableProperty]
    public partial bool IsFfmpegFound { get; set; }

    [ObservableProperty]
    public partial string FfmpegStatus { get; set; }

    [ObservableProperty]
    public partial string FfmpegPath { get; set; }

    [ObservableProperty]
    public partial string FfmpegCapabilities { get; set; }

    [ObservableProperty]
    public partial string TeamsFolder { get; set; }

    [ObservableProperty]
    public partial string TeamsFolderHint { get; set; }

    [ObservableProperty]
    public partial bool IsTeamsFolderOverridden { get; set; }

    public void Dispose()
    {
        _settings.Changed -= OnSettingsChanged;
        _ffmpeg.Changed -= OnFfmpegChanged;
    }

    partial void OnThemeChanged(ThemePreference value) => Save(settings => settings with { Theme = value });

    partial void OnScaleModeChanged(ScaleMode value) => SaveConversion(options => options with { ScaleMode = value });

    partial void OnFrameTimingChanged(FrameTiming value) => SaveConversion(options => options with { FrameTiming = value });

    partial void OnCrfChanged(int value) => SaveConversion(options => options with { Crf = value });

    partial void OnBackgroundFillChanged(BackgroundFill value) => SaveConversion(options => options with { BackgroundFill = value });

    partial void OnFrameRateLimitChanged(FrameRateLimit value) => SaveConversion(options => options with { FrameRateLimit = value });

    partial void OnPixelArtScalingChanged(bool value) => SaveConversion(options => options with { PixelArtScaling = value });

    [RelayCommand]
    private Task InstallFfmpegAsync() => _setup.RunAsync();

    [RelayCommand]
    private Task BrowseFfmpegAsync() => _setup.LocateAsync();

    [RelayCommand]
    private async Task DetectFfmpegAsync()
    {
        await _ffmpeg.RefreshAsync();
        UpdateFfmpeg();
    }

    [RelayCommand]
    private void OpenTeamsFolder()
    {
        if (Directory.Exists(TeamsFolder))
        {
            _shell.OpenFolder(TeamsFolder);
        }
    }

    [RelayCommand]
    private void ChooseTeamsFolder()
    {
        var folder = _filePicker.PickFolder("Choose the Teams “Backgrounds” folder", Directory.Exists(TeamsFolder) ? TeamsFolder : null);
        if (folder is not null)
        {
            _settings.Update(settings => settings with { BackgroundsFolderOverride = folder });
        }
    }

    [RelayCommand]
    private void UseAutomaticTeamsFolder() => _settings.Update(settings => settings with { BackgroundsFolderOverride = null });

    [RelayCommand]
    private void OpenBackupsFolder() => _shell.OpenFolder(_paths.BackupsFolder);

    [RelayCommand]
    private void OpenLogsFolder() => _shell.OpenFolder(_paths.LogsFolder);

    private void Save(Func<AppSettings, AppSettings> change)
    {
        if (!_syncing)
        {
            _settings.Update(change);
        }
    }

    private void SaveConversion(Func<ConversionOptions, ConversionOptions> change) =>
        Save(settings => settings with { Conversion = change(settings.Conversion) });

    private void LoadFrom(AppSettings settings)
    {
        _syncing = true;
        try
        {
            Theme = settings.Theme;
            ScaleMode = settings.Conversion.ScaleMode;
            FrameTiming = settings.Conversion.FrameTiming;
            Crf = settings.Conversion.Crf;
            BackgroundFill = settings.Conversion.BackgroundFill;
            FrameRateLimit = settings.Conversion.FrameRateLimit;
            PixelArtScaling = settings.Conversion.PixelArtScaling;

            var installation = _teamsLocator.Locate(settings.BackgroundsFolderOverride);
            IsTeamsFolderOverridden = settings.BackgroundsFolderOverride is not null;
            TeamsFolder = installation?.BackgroundsFolder ?? settings.BackgroundsFolderOverride ?? "Not found";
            TeamsFolderHint = IsTeamsFolderOverridden
                ? "Chosen by you"
                : installation is null
                    ? "No MSTeams_* package with a Backgrounds folder was found"
                    : "Found automatically by looking for any MSTeams_* package";
        }
        finally
        {
            _syncing = false;
        }
    }

    private void UpdateFfmpeg()
    {
        var installation = _ffmpeg.Current;
        IsFfmpegFound = installation is not null;
        FfmpegStatus = installation is null ? "Not found" : "Found · " + installation.VersionText;
        FfmpegPath = installation?.FfmpegPath ?? "Not on PATH and not in the usual install folders";
        FfmpegCapabilities = installation is null
            ? "Install it with winget, or point the app at an ffmpeg.exe you already have."
            : string.Join(" · ",
                installation.H264Encoder switch
                {
                    "libx264" => "H.264 via libx264",
                    "h264_mf" => "H.264 via Media Foundation",
                    null => "no H.264 encoder",
                    var other => "H.264 via " + other
                },
                installation.SupportsAnimatedWebp ? "animated WebP supported" : "animated WebP needs FFmpeg 9+",
                installation.CanToneMapHdr ? "HDR tone mapping" : "no HDR tone mapping");
    }

    private void OnSettingsChanged(object? sender, AppSettings settings) => _dispatcher.Post(() => LoadFrom(settings));

    private void OnFfmpegChanged(object? sender, EventArgs e) => _dispatcher.Post(UpdateFfmpeg);

    private static string ReadVersion()
    {
        var informational = typeof(SettingsViewModel).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "1.0.0";
        var plus = informational.IndexOf('+');
        return plus > 0 ? informational.Substring(0, plus) : informational;
    }
}
