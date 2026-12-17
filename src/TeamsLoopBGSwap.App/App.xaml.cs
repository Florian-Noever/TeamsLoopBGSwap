using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using TeamsLoopBGSwap.App.Behaviors;
using TeamsLoopBGSwap.App.Hosting;
using TeamsLoopBGSwap.App.Services;
using TeamsLoopBGSwap.App.Views;
using TeamsLoopBGSwap.Core;
using TeamsLoopBGSwap.Core.Infrastructure;

namespace TeamsLoopBGSwap.App;

public partial class App
{
    private IHost? _host;
    private ILogger<App>? _logger;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        HandCursor.RegisterForInteractiveControls();

        var logFile = Path.Combine(AppPaths.For(new SystemEnvironment()).LogsFolder, "teamsloopbgswap-.log");
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory,
            DisableDefaults = true
        });

        builder.Services.AddSerilog((_, configuration) => configuration
            .MinimumLevel.Information()
            .WriteTo.File(logFile, rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7, formatProvider: System.Globalization.CultureInfo.InvariantCulture));
        builder.Services
            .AddTeamsLoopBGSwapCore()
            .AddTeamsLoopBGSwapUi();

        _host = builder.Build();
        _logger = _host.Services.GetRequiredService<ILogger<App>>();
        await _host.StartAsync();

        var window = _host.Services.GetRequiredService<MainWindow>();
        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        ReportUnexpected(e.Exception);
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception && _logger is not null)
        {
            AppLog.UnhandledException(_logger, exception);
        }
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        e.SetObserved();
        if (_logger is not null)
        {
            AppLog.UnhandledException(_logger, e.Exception);
        }
    }

    private void ReportUnexpected(Exception exception)
    {
        if (_logger is not null)
        {
            AppLog.UnhandledException(_logger, exception);
        }

        var dialogs = _host?.Services.GetService<IDialogService>();
        if (dialogs is null || MainWindow is not { IsLoaded: true })
        {
            System.Windows.MessageBox.Show(exception.Message, "TeamsLoopBGSwap", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        _ = dialogs.ShowMessageAsync("Something went wrong", exception.Message, exception.ToString());
    }
}
