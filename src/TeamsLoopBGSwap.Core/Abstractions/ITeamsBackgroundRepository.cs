using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Abstractions;

public interface ITeamsBackgroundRepository : IDisposable
{
    event EventHandler? Changed;

    IReadOnlyList<TeamsBackground> GetAll(TeamsInstallation installation);

    void Watch(TeamsInstallation installation);
}
