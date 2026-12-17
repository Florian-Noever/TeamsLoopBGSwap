using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TeamsLoopBGSwap.App.Services;
using TeamsLoopBGSwap.Core.Abstractions;

namespace TeamsLoopBGSwap.App.ViewModels;

public sealed partial class FfmpegSetupCoordinator(
    IFfmpegService ffmpeg,
    IFfmpegInstaller installer,
    IDialogService dialogs,
    INotificationService notifications,
    IFilePickerService filePicker) : ObservableObject
{
    [ObservableProperty]
    public partial bool IsInstalling { get; set; }

    public async Task RunAsync()
    {
        var choice = await dialogs.ShowFfmpegSetupAsync(installer.DisplayCommand, installer.IsWingetAvailable());
        if (choice == FfmpegSetupChoice.InstallWithWinget)
        {
            await InstallAsync();
        }
        else if (choice == FfmpegSetupChoice.Locate)
        {
            await LocateAsync();
        }
    }

    public async Task InstallAsync()
    {
        if (IsInstalling)
        {
            return;
        }

        IsInstalling = true;
        try
        {
            var exitCode = await installer.InstallAsync();
            var installation = await ffmpeg.RefreshAsync();
            if (installation is not null)
            {
                notifications.Show("FFmpeg is ready", $"Found FFmpeg {installation.VersionText}.", NotificationKind.Success);
            }
            else
            {
                notifications.Show("FFmpeg still wasn't found", $"winget finished with exit code {exitCode}. Try again, or use “Locate ffmpeg.exe…”.", NotificationKind.Warning);
            }
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            notifications.Show("The installer couldn't be started", exception.Message, NotificationKind.Error);
        }
        finally
        {
            IsInstalling = false;
        }
    }

    public async Task LocateAsync()
    {
        var path = filePicker.PickFfmpegExecutable();
        if (path is null)
        {
            return;
        }

        var installation = await ffmpeg.UseCustomPathAsync(path);
        if (installation is null)
        {
            notifications.Show("That doesn't look like FFmpeg", "Pick ffmpeg.exe from a full FFmpeg build; ffprobe.exe has to be in the same folder.", NotificationKind.Error);
        }
        else
        {
            notifications.Show("FFmpeg is ready", $"Using FFmpeg {installation.VersionText}.", NotificationKind.Success);
        }
    }
}
