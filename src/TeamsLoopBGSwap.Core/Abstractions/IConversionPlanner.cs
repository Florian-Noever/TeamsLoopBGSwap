using TeamsLoopBGSwap.Core.Models;

namespace TeamsLoopBGSwap.Core.Abstractions;

public interface IConversionPlanner
{
    ConversionPlan Plan(MediaInfo source, VideoTarget target, ConversionOptions options, FfmpegInstallation ffmpeg);
}
