using System.Windows;
using TeamsLoopBGSwap.Core.Models;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace TeamsLoopBGSwap.App.Services;

public interface IAppThemeService
{
    bool IsDark { get; }

    void Apply(ThemePreference preference, Window window);
}

public sealed class AppThemeService : IAppThemeService
{
    private bool _watching;

    public bool IsDark => ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark;

    public void Apply(ThemePreference preference, Window window)
    {
        if (preference == ThemePreference.System)
        {
            ApplicationThemeManager.ApplySystemTheme(true);
            if (!_watching)
            {
                SystemThemeWatcher.Watch(window, WindowBackdropType.Mica, true);
                _watching = true;
            }

            return;
        }

        if (_watching)
        {
            SystemThemeWatcher.UnWatch(window);
            _watching = false;
        }

        ApplicationThemeManager.Apply(preference == ThemePreference.Light ? ApplicationTheme.Light : ApplicationTheme.Dark, WindowBackdropType.Mica, true);
    }
}
