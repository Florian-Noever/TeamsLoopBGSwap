using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Abstractions;

public interface ISettingsRepository
{
    AppSettings Load();

    void Save(AppSettings settings);
}
