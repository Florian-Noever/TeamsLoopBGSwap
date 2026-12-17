using System.Diagnostics;
using System.Windows;

namespace TeamsLoopBGSwap.App.Services;

public interface IShellService
{
    void OpenFolder(string path);

    void OpenUrl(string url);

    void CopyText(string text);
}

public sealed class ShellService : IShellService
{
    public void OpenFolder(string path)
    {
        Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo("explorer.exe", "\"" + path + "\"") { UseShellExecute = true })?.Dispose();
    }

    public void OpenUrl(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose();

    public void CopyText(string text) => Clipboard.SetText(text);
}
