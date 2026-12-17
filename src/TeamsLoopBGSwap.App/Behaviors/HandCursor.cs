using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using CardControl = Wpf.Ui.Controls.CardControl;

namespace TeamsLoopBGSwap.App.Behaviors;

public static class HandCursor
{
    private static bool _registered;

    public static void RegisterForInteractiveControls()
    {
        if (_registered)
        {
            return;
        }

        _registered = true;
        EventManager.RegisterClassHandler(typeof(FrameworkElement), Mouse.QueryCursorEvent, new QueryCursorEventHandler(OnQueryCursor));
    }

    private static void OnQueryCursor(object sender, QueryCursorEventArgs e)
    {
        if (e.Handled || sender is not FrameworkElement element || !IsInteractive(element))
        {
            return;
        }

        e.Cursor = element.IsEnabled ? Cursors.Hand : Cursors.Arrow;
        e.Handled = true;
    }

    private static bool IsInteractive(FrameworkElement element) => element switch
    {
        CardControl => false,
        ButtonBase when element.TemplatedParent is ScrollBar => false,
        ButtonBase or ComboBox or ListBoxItem or MenuItem or TabItem or Slider => true,
        _ => false
    };
}
