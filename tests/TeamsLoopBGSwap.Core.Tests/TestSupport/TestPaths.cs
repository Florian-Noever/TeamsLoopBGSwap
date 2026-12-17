namespace TeamsLoopBGSwap.Core.Tests.TestSupport;

internal static class TestPaths
{
    public static string Root { get; } = Path.Combine(Path.GetPathRoot(Path.GetTempPath())!, "tlbs");

    public static string Combine(params string[] parts) => Path.Combine([Root, .. parts]);
}
