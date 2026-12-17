using System.Diagnostics;
using TeamsLoopBGSwap.Core.Abstractions;

namespace TeamsLoopBGSwap.Core.Infrastructure;

public sealed class VisibleConsoleRunner : IVisibleConsoleRunner
{
    public async Task<int> RunAsync(string title, string commandLine, CancellationToken cancellationToken = default)
    {
        var startInfo = new ProcessStartInfo("cmd.exe", $"/c title {title} & {commandLine}")
        {
            UseShellExecute = true,
            WindowStyle = ProcessWindowStyle.Normal
        };

        using var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        var exited = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        process.Exited += (_, _) => exited.TrySetResult(process.ExitCode);

        if (!process.Start())
        {
            throw new InvalidOperationException("The console window could not be started.");
        }

        using var registration = cancellationToken.Register(() => exited.TrySetCanceled(cancellationToken));
        return await exited.Task.ConfigureAwait(false);
    }
}
