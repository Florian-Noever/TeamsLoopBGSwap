using System.Windows;
using Microsoft.Win32;
using Ookii.Dialogs.Wpf;

namespace TeamsLoopBGSwap.App.Services;

public interface IFilePickerService
{
    string? PickMediaFile(string? initialFolder);

    string? PickFfmpegExecutable();

    string? PickFolder(string description, string? initialFolder);
}

public sealed class FilePickerService : IFilePickerService
{
    private const string VideoPatterns = "*.mp4;*.m4v;*.mov;*.mkv;*.webm;*.avi;*.wmv;*.flv;*.mpg;*.mpeg;*.ts;*.mts;*.m2ts;*.3gp";
    private const string AnimatedImagePatterns = "*.gif;*.png;*.apng;*.webp;*.avif;*.avifs;*.jxl";

    public string? PickMediaFile(string? initialFolder)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose a video or animated image",
            Filter = $"Videos and animated images|{VideoPatterns};{AnimatedImagePatterns}|Videos|{VideoPatterns}|Animated images|{AnimatedImagePatterns}|All files|*.*",
            CheckFileExists = true
        };

        if (initialFolder is not null && Directory.Exists(initialFolder))
        {
            dialog.InitialDirectory = initialFolder;
        }

        return dialog.ShowDialog(Application.Current.MainWindow) == true ? dialog.FileName : null;
    }

    public string? PickFfmpegExecutable()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Locate ffmpeg.exe",
            Filter = "ffmpeg.exe|ffmpeg.exe|Programs|*.exe",
            CheckFileExists = true
        };

        return dialog.ShowDialog(Application.Current.MainWindow) == true ? dialog.FileName : null;
    }

    public string? PickFolder(string description, string? initialFolder)
    {
        var dialog = new VistaFolderBrowserDialog
        {
            Description = description,
            UseDescriptionForTitle = true,
            SelectedPath = initialFolder is not null && Directory.Exists(initialFolder) ? initialFolder + Path.DirectorySeparatorChar : string.Empty
        };

        return dialog.ShowDialog(Application.Current.MainWindow) == true ? dialog.SelectedPath : null;
    }
}
