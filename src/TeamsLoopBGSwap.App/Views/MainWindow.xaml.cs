using System.Windows;
using TeamsLoopBGSwap.App.Behaviors;
using TeamsLoopBGSwap.App.Services;
using TeamsLoopBGSwap.App.ViewModels;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Models;
using Wpf.Ui;

namespace TeamsLoopBGSwap.App.Views;

public partial class MainWindow
{
    private readonly MainWindowViewModel _viewModel;
    private readonly IAppThemeService _themeService;
    private readonly ISettingsService _settings;
    private ThemePreference? _appliedTheme;

    public MainWindow(
        MainWindowViewModel viewModel,
        IContentDialogService contentDialogService,
        ISnackbarService snackbarService,
        IAppThemeService themeService,
        ISettingsService settings)
    {
        _viewModel = viewModel;
        _themeService = themeService;
        _settings = settings;
        DataContext = viewModel;
        InitializeComponent();
        CaptionButtonLayout.FitToTitleBar(AppTitleBar);
        contentDialogService.SetDialogHost(DialogHost);
        snackbarService.SetSnackbarPresenter(SnackbarPresenter);
        SourceInitialized += (_, _) => CaptionButtonCursor.Attach(this);
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        ApplyTheme(_settings.Current.Theme);
        _settings.Changed += (_, settings) => Dispatcher.InvokeAsync(() => ApplyTheme(settings.Theme));
        await _viewModel.InitializeAsync();
    }

    private void ApplyTheme(ThemePreference preference)
    {
        if (_appliedTheme == preference)
        {
            return;
        }

        _appliedTheme = preference;
        _themeService.Apply(preference, this);
    }
}
