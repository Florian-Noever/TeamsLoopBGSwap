using System.Windows;
using System.Windows.Controls;
using TeamsLoopBGSwap.App.Views.Dialogs;
using Wpf.Ui;
using Wpf.Ui.Controls;
using TextBlock = System.Windows.Controls.TextBlock;
using TextBox = System.Windows.Controls.TextBox;

namespace TeamsLoopBGSwap.App.Services;

public enum FfmpegSetupChoice
{
    None,
    InstallWithWinget,
    Locate
}

public interface IDialogService
{
    Task<FfmpegSetupChoice> ShowFfmpegSetupAsync(string command, bool wingetAvailable);

    Task<bool> ConfirmAsync(string title, string message, string confirmText);

    Task ShowMessageAsync(string title, string message, string? details = null);
}

public sealed class DialogService(IContentDialogService contentDialogService) : IDialogService
{
    public async Task<FfmpegSetupChoice> ShowFfmpegSetupAsync(string command, bool wingetAvailable)
    {
        var dialog = new ContentDialog
        {
            Title = "Set up FFmpeg",
            Content = new FfmpegSetupContent(command, wingetAvailable),
            PrimaryButtonText = "Install with winget",
            IsPrimaryButtonEnabled = wingetAvailable,
            SecondaryButtonText = "Locate ffmpeg.exe…",
            CloseButtonText = "Not now",
            DefaultButton = wingetAvailable ? ContentDialogButton.Primary : ContentDialogButton.Secondary
        };

        var result = await contentDialogService.ShowAsync(dialog, CancellationToken.None);
        return result switch
        {
            ContentDialogResult.Primary => FfmpegSetupChoice.InstallWithWinget,
            ContentDialogResult.Secondary => FfmpegSetupChoice.Locate,
            _ => FfmpegSetupChoice.None
        };
    }

    public async Task<bool> ConfirmAsync(string title, string message, string confirmText)
    {
        var dialog = new ContentDialog
        {
            Title = title,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, MaxWidth = 460 },
            PrimaryButtonText = confirmText,
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close
        };

        return await contentDialogService.ShowAsync(dialog, CancellationToken.None) == ContentDialogResult.Primary;
    }

    public async Task ShowMessageAsync(string title, string message, string? details = null)
    {
        var panel = new StackPanel { MaxWidth = 520 };
        panel.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap });
        if (!string.IsNullOrWhiteSpace(details))
        {
            panel.Children.Add(new TextBox
            {
                Text = details,
                IsReadOnly = true,
                TextWrapping = TextWrapping.Wrap,
                MaxHeight = 220,
                Margin = new Thickness(0, 12, 0, 0),
                FontFamily = new System.Windows.Media.FontFamily("Cascadia Mono, Consolas"),
                FontSize = 12,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            });
        }

        var dialog = new ContentDialog { Title = title, Content = panel, CloseButtonText = "Close", DefaultButton = ContentDialogButton.Close };
        await contentDialogService.ShowAsync(dialog, CancellationToken.None);
    }
}
