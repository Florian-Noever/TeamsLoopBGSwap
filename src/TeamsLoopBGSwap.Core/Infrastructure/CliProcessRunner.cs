using System.Text;
using CliWrap;
using TeamsLoopBGSwap.Core.Abstractions;

namespace TeamsLoopBGSwap.Core.Infrastructure;

public sealed class CliProcessRunner : IProcessRunner
{
    public async Task<ProcessResult> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        Action<string>? onOutputLine = null,
        CancellationToken cancellationToken = default)
    {
        var output = new StringBuilder();
        var error = new StringBuilder();

        // Not PipeTarget.Merge: on .NET Framework it throws NotSupportedException (CliWrap 3.12's SimplexStream.Flush).
        var outputTarget = onOutputLine is null
            ? PipeTarget.ToStringBuilder(output, Encoding.UTF8)
            : PipeTarget.ToDelegate(
                line =>
                {
                    output.AppendLine(line);
                    onOutputLine(line);
                },
                Encoding.UTF8);

        var result = await Cli.Wrap(fileName)
            .WithArguments(arguments)
            .WithValidation(CommandResultValidation.None)
            .WithStandardOutputPipe(outputTarget)
            .WithStandardErrorPipe(PipeTarget.ToStringBuilder(error, Encoding.UTF8))
            .ExecuteAsync(cancellationToken)
            .ConfigureAwait(false);

        return new ProcessResult(result.ExitCode, output.ToString(), error.ToString());
    }

    public async Task<ProcessResult> RunToStreamAsync(string fileName, IReadOnlyList<string> arguments, Stream standardOutput, CancellationToken cancellationToken = default)
    {
        var error = new StringBuilder();
        var result = await Cli.Wrap(fileName)
            .WithArguments(arguments)
            .WithValidation(CommandResultValidation.None)
            .WithStandardOutputPipe(PipeTarget.ToStream(standardOutput))
            .WithStandardErrorPipe(PipeTarget.ToStringBuilder(error, Encoding.UTF8))
            .ExecuteAsync(cancellationToken)
            .ConfigureAwait(false);
        return new ProcessResult(result.ExitCode, string.Empty, error.ToString());
    }
}
