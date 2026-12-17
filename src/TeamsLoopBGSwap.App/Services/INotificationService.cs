using System.Windows;
using System.Windows.Controls;
using Wpf.Ui;
using Wpf.Ui.Controls;
using Button = Wpf.Ui.Controls.Button;
using TextBlock = System.Windows.Controls.TextBlock;

namespace TeamsLoopBGSwap.App.Services;

public enum NotificationKind
{
    Info,
    Success,
    Warning,
    Error
}

public interface INotificationService
{
    void Show(string title, string message, NotificationKind kind = NotificationKind.Info, string? actionText = null, Func<Task>? action = null);
}

public sealed class SnackbarNotificationService(ISnackbarService snackbarService) : INotificationService
{
    public void Show(string title, string message, NotificationKind kind = NotificationKind.Info, string? actionText = null, Func<Task>? action = null)
    {
        var presenter = snackbarService.GetSnackbarPresenter();
        if (presenter is null)
        {
            return;
        }

        var snackbar = new Snackbar(presenter)
        {
            Title = title,
            Content = BuildContent(message, actionText, action),
            Appearance = kind switch
            {
                NotificationKind.Success => ControlAppearance.Success,
                NotificationKind.Warning => ControlAppearance.Caution,
                NotificationKind.Error => ControlAppearance.Danger,
                _ => ControlAppearance.Secondary
            },
            Icon = new SymbolIcon
            {
                Symbol = kind switch
                {
                    NotificationKind.Success => SymbolRegular.CheckmarkCircle24,
                    NotificationKind.Warning => SymbolRegular.Warning24,
                    NotificationKind.Error => SymbolRegular.ErrorCircle24,
                    _ => SymbolRegular.Info24
                }
            },
            Timeout = TimeSpan.FromSeconds(action is null ? 6 : 10),
            IsCloseButtonEnabled = true
        };
        snackbar.Show();
    }

    private static object BuildContent(string message, string? actionText, Func<Task>? action)
    {
        var text = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap };
        if (action is null || actionText is null)
        {
            return text;
        }

        var button = new Button { Content = actionText, Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        button.Click += async (_, _) =>
        {
            button.IsEnabled = false;
            await action();
        };

        var panel = new StackPanel();
        panel.Children.Add(text);
        panel.Children.Add(button);
        return panel;
    }
}
