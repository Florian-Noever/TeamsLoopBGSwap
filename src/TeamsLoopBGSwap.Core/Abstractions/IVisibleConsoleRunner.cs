namespace TeamsLoopBGSwap.Core.Abstractions;

public interface IVisibleConsoleRunner
{
    Task<int> RunAsync(string title, string commandLine, CancellationToken cancellationToken = default);
}
