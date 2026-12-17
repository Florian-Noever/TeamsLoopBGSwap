using System.IO.Abstractions;
using Microsoft.Extensions.Logging;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Infrastructure;
using TeamsLoopBGSwap.Core.Models;
using TeamsLoopBGSwap.Core.Services.Ffmpeg;

namespace TeamsLoopBGSwap.Core.Services.Media;

public sealed class FfmpegMediaConverter(
    IProcessRunner processRunner,
    IMediaProbe probe,
    IFileSystem fileSystem,
    ILogger<FfmpegMediaConverter> logger) : IMediaConverter
{
    private const int ErrorTailLength = 4000;

    public async Task<MediaInfo> ConvertAsync(
        FfmpegInstallation ffmpeg,
        string sourcePath,
        ConversionPlan plan,
        string outputPath,
        IProgress<ConversionProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var directory = fileSystem.Path.GetDirectoryName(outputPath);
        if (directory is { Length: > 0 })
        {
            fileSystem.Directory.CreateDirectory(directory);
        }

        var partialPath = outputPath + ".partial";
        List<string> arguments = ["-hide_banner", "-nostdin", "-y", "-v", "error", "-i", sourcePath, .. plan.Arguments, "-progress", "pipe:1", "-nostats", "-f", "mp4", partialPath];
        if (logger.IsEnabled(LogLevel.Information))
        {
            var commandLine = string.Join(" ", arguments.Select(Quote));
            CoreLog.RunningFfmpeg(logger, commandLine);
        }

        var parser = new FfmpegProgressParser(plan.ExpectedDuration, plan.ExpectedFrameCount);
        try
        {
            var result = await processRunner.RunAsync(
                ffmpeg.FfmpegPath,
                arguments,
                line =>
                {
                    if (parser.Accept(line) is { } update)
                    {
                        progress?.Report(update);
                    }
                },
                cancellationToken).ConfigureAwait(false);

            if (result.ExitCode != 0)
            {
                var error = Tail(result.StandardError);
                CoreLog.FfmpegFailed(logger, result.ExitCode, error);
                throw new MediaConversionException("FFmpeg could not convert this file.", error);
            }

            var output = await probe.ProbeAsync(ffmpeg, partialPath, cancellationToken).ConfigureAwait(false);
            var frames = plan.RequiresExactTiming
                ? await probe.ProbePresentedFrameDurationsAsync(ffmpeg, partialPath, cancellationToken).ConfigureAwait(false)
                : [];

            var problems = ConversionValidator.Validate(plan, output, frames);
            if (problems.Count > 0)
            {
                var details = string.Join(Environment.NewLine, problems);
                CoreLog.ValidationFailed(logger, details);
                throw new MediaConversionException("The converted video does not match the source exactly.", details);
            }

            if (fileSystem.File.Exists(outputPath))
            {
                fileSystem.File.Delete(outputPath);
            }

            fileSystem.File.Move(partialPath, outputPath);
            progress?.Report(new ConversionProgress(1, plan.ExpectedFrameCount ?? 0, plan.ExpectedFrameCount));
            return output with { FilePath = outputPath, SizeBytes = fileSystem.FileInfo.New(outputPath).Length };
        }
        finally
        {
            if (fileSystem.File.Exists(partialPath))
            {
                fileSystem.File.Delete(partialPath);
            }
        }
    }

    private static string Quote(string argument) =>
        argument.IndexOfAny([' ', ';', '[', ']']) >= 0 ? "\"" + argument + "\"" : argument;

    private static string Tail(string text)
    {
        var trimmed = text.Trim();
        return trimmed.Length <= ErrorTailLength ? trimmed : trimmed.Substring(trimmed.Length - ErrorTailLength);
    }
}
