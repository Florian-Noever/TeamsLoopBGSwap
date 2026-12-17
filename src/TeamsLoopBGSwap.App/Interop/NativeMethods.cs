using System.Runtime.InteropServices;

namespace TeamsLoopBGSwap.App.Interop;

internal static class NativeMethods
{
    public const int WmSetCursor = 0x0020;
    public const short HtMinButton = 8;
    public const short HtMaxButton = 9;
    public const short HtClose = 20;
    public const short HtHelp = 21;
    public const int IdcHand = 32649;

    [DllImport("user32.dll", EntryPoint = "LoadCursorW", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static extern IntPtr LoadCursor(IntPtr instance, IntPtr cursorName);

    [DllImport("user32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static extern IntPtr SetCursor(IntPtr cursor);
}
