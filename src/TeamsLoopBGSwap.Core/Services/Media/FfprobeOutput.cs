namespace TeamsLoopBGSwap.Core.Services.Media;

internal sealed class FfprobeOutput
{
    public FfprobeFormat? Format { get; set; }

    public List<FfprobeStream> Streams { get; set; } = [];

    public List<FfprobeFrame> Frames { get; set; } = [];
}

internal sealed class FfprobeFormat
{
    public string? FormatName { get; set; }

    public string? Duration { get; set; }
}

internal sealed class FfprobeStream
{
    public int Index { get; set; }

    public string? CodecType { get; set; }

    public string? CodecName { get; set; }

    public int? Width { get; set; }

    public int? Height { get; set; }

    public string? PixFmt { get; set; }

    public string? AvgFrameRate { get; set; }

    public string? RFrameRate { get; set; }

    public string? NbFrames { get; set; }

    public string? Duration { get; set; }

    public string? ColorTransfer { get; set; }

    public FfprobeDisposition? Disposition { get; set; }
}

internal sealed class FfprobeDisposition
{
    public int AttachedPic { get; set; }
}

internal sealed class FfprobeFrame
{
    public string? BestEffortTimestampTime { get; set; }

    public string? PtsTime { get; set; }

    public string? DurationTime { get; set; }

    public string? PktDurationTime { get; set; }
}
