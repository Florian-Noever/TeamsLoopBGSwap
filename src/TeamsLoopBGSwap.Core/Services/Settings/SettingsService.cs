using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Services.Settings;

public sealed class SettingsService : ISettingsService
{
    private readonly ISettingsRepository _repository;
    private readonly object _gate = new();

    public SettingsService(ISettingsRepository repository)
    {
        _repository = repository;
        Current = repository.Load();
    }

    public AppSettings Current { get; private set; }

    public event EventHandler<AppSettings>? Changed;

    public void Update(Func<AppSettings, AppSettings> change)
    {
        AppSettings updated;
        lock (_gate)
        {
            updated = change(Current);
            if (updated == Current)
            {
                return;
            }

            Current = updated;
            _repository.Save(updated);
        }

        Changed?.Invoke(this, updated);
    }
}
