using System.Windows;
using System.Windows.Interop;
using TeamsLoopBGSwap.App.Interop;

namespace TeamsLoopBGSwap.App.Behaviors;

public static class CaptionButtonCursor
{
    private static readonly HwndSourceHook Hook = OnWindowMessage;
    private static readonly Lazy<IntPtr> HandCursorHandle = new(() => NativeMethods.LoadCursor(IntPtr.Zero, new IntPtr(NativeMethods.IdcHand)));

    public static void Attach(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        HwndSource.FromHwnd(handle)?.AddHook(Hook);
    }

    private static IntPtr OnWindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message != NativeMethods.WmSetCursor || !IsCaptionButton(unchecked((short)lParam.ToInt64())))
        {
            return IntPtr.Zero;
        }

        NativeMethods.SetCursor(HandCursorHandle.Value);
        handled = true;
        return new IntPtr(1);
    }

    private static bool IsCaptionButton(short hitTest) =>
        hitTest is NativeMethods.HtMinButton or NativeMethods.HtMaxButton or NativeMethods.HtClose or NativeMethods.HtHelp;
}
