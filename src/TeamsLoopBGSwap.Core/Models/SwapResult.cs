namespace TeamsLoopBGSwap.Core.Models;

public enum SwapError
{
    None,
    NotFound,
    FileInUse,
    AccessDenied,
    NoBackup,
    VerificationFailed,
    Failed
}

public sealed record SwapResult(SwapError Error, string? Message = null)
{
    public static SwapResult Success { get; } = new(SwapError.None);

    public bool Succeeded => Error == SwapError.None;

    public static SwapResult Fail(SwapError error, string message) => new(error, message);
}
