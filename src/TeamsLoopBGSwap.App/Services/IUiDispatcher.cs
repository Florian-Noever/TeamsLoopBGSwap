using System.Windows;

namespace TeamsLoopBGSwap.App.Services;

public interface IUiDispatcher
{
    void Post(Action action);
}

public sealed class WpfUiDispatcher : IUiDispatcher
{
    public void Post(Action action) => Application.Current?.Dispatcher.InvokeAsync(action);
}
