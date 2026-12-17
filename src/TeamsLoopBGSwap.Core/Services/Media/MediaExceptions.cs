namespace TeamsLoopBGSwap.Core.Services.Media;

public class MediaException : Exception
{
    public MediaException()
    {
    }

    public MediaException(string message)
        : base(message)
    {
    }

    public MediaException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public MediaException(string message, string? details)
        : base(message)
    {
        Details = details;
    }

    public string? Details { get; }
}

public sealed class MediaProbeException : MediaException
{
    public MediaProbeException()
    {
    }

    public MediaProbeException(string message)
        : base(message)
    {
    }

    public MediaProbeException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public MediaProbeException(string message, string? details)
        : base(message, details)
    {
    }
}

public sealed class MediaConversionException : MediaException
{
    public MediaConversionException()
    {
    }

    public MediaConversionException(string message)
        : base(message)
    {
    }

    public MediaConversionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public MediaConversionException(string message, string? details)
        : base(message, details)
    {
    }
}
