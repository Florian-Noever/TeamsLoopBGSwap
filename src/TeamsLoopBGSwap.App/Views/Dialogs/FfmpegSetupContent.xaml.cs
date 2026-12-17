using System.Windows;

namespace TeamsLoopBGSwap.App.Views.Dialogs;

public partial class FfmpegSetupContent
{
    public FfmpegSetupContent(string command, bool wingetAvailable)
    {
        InitializeComponent();
        CommandText.Text = command;
        WingetMissing.Visibility = wingetAvailable ? Visibility.Collapsed : Visibility.Visible;
        WingetHint.Visibility = wingetAvailable ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnCopyClick(object sender, RoutedEventArgs e) => Clipboard.SetText(CommandText.Text);
}
