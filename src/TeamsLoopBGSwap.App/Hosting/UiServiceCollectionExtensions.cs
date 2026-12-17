using Microsoft.Extensions.DependencyInjection;
using TeamsLoopBGSwap.App.Services;
using TeamsLoopBGSwap.App.ViewModels;
using TeamsLoopBGSwap.App.Views;
using Wpf.Ui;

namespace TeamsLoopBGSwap.App.Hosting;

public static class UiServiceCollectionExtensions
{
    public static IServiceCollection AddTeamsLoopBGSwapUi(this IServiceCollection services)
    {
        services.AddSingleton<IContentDialogService, ContentDialogService>();
        services.AddSingleton<ISnackbarService, SnackbarService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<INotificationService, SnackbarNotificationService>();
        services.AddSingleton<IFilePickerService, FilePickerService>();
        services.AddSingleton<IShellService, ShellService>();
        services.AddSingleton<IAppThemeService, AppThemeService>();
        services.AddSingleton<IUiDispatcher, WpfUiDispatcher>();

        services.AddSingleton<FfmpegSetupCoordinator>();
        services.AddSingleton<SwapViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<MainWindow>();
        return services;
    }
}
