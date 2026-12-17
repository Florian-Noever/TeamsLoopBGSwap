using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Services.Ffmpeg;

public sealed class FfmpegService(IFfmpegLocator locator, ISettingsService settings) : IFfmpegService
{
    private FfmpegInstallation? _current;

    public FfmpegInstallation? Current => _current;

    public event EventHandler? Changed;

    public async Task<FfmpegInstallation?> RefreshAsync(CancellationToken cancellationToken = default)
    {
        var installation = await locator.LocateAsync(settings.Current.FfmpegPath, cancellationToken).ConfigureAwait(false);
        SetCurrent(installation);
        return installation;
    }

    public async Task<FfmpegInstallation?> UseCustomPathAsync(string ffmpegPath, CancellationToken cancellationToken = default)
    {
        var installation = await locator.InspectAsync(ffmpegPath, cancellationToken).ConfigureAwait(false);
        if (installation is null)
        {
            return null;
        }

        settings.Update(current => current with { FfmpegPath = installation.FfmpegPath });
        SetCurrent(installation);
        return installation;
    }

    private void SetCurrent(FfmpegInstallation? installation)
    {
        var changed = !Equals(_current?.FfmpegPath, installation?.FfmpegPath) || !Equals(_current?.VersionText, installation?.VersionText);
        _current = installation;
        if (changed)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
