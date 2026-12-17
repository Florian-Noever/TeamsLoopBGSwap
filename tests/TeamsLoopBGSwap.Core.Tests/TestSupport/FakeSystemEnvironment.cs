using TeamsLoopBGSwap.Core.Abstractions;

namespace TeamsLoopBGSwap.Core.Tests.TestSupport;

internal sealed class FakeSystemEnvironment(string root, bool isWindows = true) : ISystemEnvironment
{
    public bool IsWindows { get; } = isWindows;

    public string LocalAppData { get; } = Path.Combine(root, "LocalAppData");

    public string ProgramData { get; } = Path.Combine(root, "ProgramData");

    public string ProgramFiles { get; } = Path.Combine(root, "ProgramFiles");

    public string UserProfile { get; } = Path.Combine(root, "User");

    public List<string> PathDirectories { get; } = [];

    public IReadOnlyList<string> GetPathDirectories() => PathDirectories;
}
