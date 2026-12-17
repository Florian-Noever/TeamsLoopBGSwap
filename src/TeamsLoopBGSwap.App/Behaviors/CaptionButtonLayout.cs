using System.Windows;
using Wpf.Ui.Controls;

namespace TeamsLoopBGSwap.App.Behaviors;

public static class CaptionButtonLayout
{
    private static readonly string[] CaptionButtonParts = ["PART_HelpButton", "PART_MinimizeButton", "PART_MaximizeButton", "PART_CloseButton"];

    public static void FitToTitleBar(TitleBar titleBar)
    {
        if (titleBar.IsLoaded)
        {
            Apply(titleBar);
            return;
        }

        titleBar.Loaded += OnTitleBarLoaded;
    }

    private static void OnTitleBarLoaded(object sender, RoutedEventArgs e)
    {
        var titleBar = (TitleBar)sender;
        titleBar.Loaded -= OnTitleBarLoaded;
        Apply(titleBar);
    }

    private static void Apply(TitleBar titleBar)
    {
        titleBar.ApplyTemplate();
        var height = double.IsNaN(titleBar.Height) ? titleBar.ActualHeight : titleBar.Height;
        if (titleBar.Template is null || height <= 0)
        {
            return;
        }

        foreach (var part in CaptionButtonParts)
        {
            if (titleBar.Template.FindName(part, titleBar) is FrameworkElement button)
            {
                button.Height = height;
            }
        }
    }
}
