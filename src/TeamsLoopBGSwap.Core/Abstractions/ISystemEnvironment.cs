namespace TeamsLoopBGSwap.Core.Abstractions;

public interface ISystemEnvironment
{
    bool IsWindows { get; }

    string LocalAppData { get; }

    string ProgramData { get; }

    string ProgramFiles { get; }

    string UserProfile { get; }

    IReadOnlyList<string> GetPathDirectories();
}
