namespace TeamsLoopBGSwap.Core.Abstractions;

public sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError);

public interface IProcessRunner
{
    Task<ProcessResult> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        Action<string>? onOutputLine = null,
        CancellationToken cancellationToken = default);

    Task<ProcessResult> RunToStreamAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        Stream standardOutput,
        CancellationToken cancellationToken = default);
}
