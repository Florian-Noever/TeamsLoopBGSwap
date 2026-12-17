namespace TeamsLoopBGSwap.Core.Models;

public sealed record FfmpegInstallation(
    string FfmpegPath,
    string FfprobePath,
    string VersionText,
    Version? Version,
    IReadOnlyCollection<string> Encoders,
    IReadOnlyCollection<string> Filters)
{
    private static readonly string[] H264EncoderPreference = ["libx264", "h264_mf", "libopenh264"];

    public string? H264Encoder => H264EncoderPreference.FirstOrDefault(Encoders.Contains);

    public bool SupportsAnimatedWebp => Version is null || Version.Major >= 9;

    public bool CanToneMapHdr => Filters.Contains("zscale") && Filters.Contains("tonemap");
}
