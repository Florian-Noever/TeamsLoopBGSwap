using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Abstractions;

public interface ITeamsLocator
{
    IReadOnlyList<TeamsInstallation> FindInstallations();

    TeamsInstallation? Locate(string? backgroundsFolderOverride);
}
