namespace TeamsLoopBGSwap.Core.Models;

public sealed record VideoTarget(int Width, int Height)
{
    public static VideoTarget Default { get; } = new(1920, 1080);

    public override string ToString() => $"{Width} × {Height}";
}
