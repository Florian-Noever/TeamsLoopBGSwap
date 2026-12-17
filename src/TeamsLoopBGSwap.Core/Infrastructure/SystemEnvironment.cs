using System.Runtime.InteropServices;
using System.Security;
using Microsoft.Win32;
using TeamsLoopBGSwap.Core.Abstractions;

namespace TeamsLoopBGSwap.Core.Infrastructure;

public sealed class SystemEnvironment : ISystemEnvironment
{
    private const string UserEnvironmentKey = "Environment";
    private const string MachineEnvironmentKey = @"SYSTEM\CurrentControlSet\Control\Session Manager\Environment";

    public bool IsWindows { get; } = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

    public string LocalAppData { get; } = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    public string ProgramData { get; } = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);

    public string ProgramFiles { get; } = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

    public string UserProfile { get; } = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    public IReadOnlyList<string> GetPathDirectories()
    {
        List<string?> pathValues = [Environment.GetEnvironmentVariable("PATH")];
        if (IsWindows)
        {
            pathValues.Add(ReadRegistryPath(Registry.CurrentUser, UserEnvironmentKey));
            pathValues.Add(ReadRegistryPath(Registry.LocalMachine, MachineEnvironmentKey));
        }

        var invalidCharacters = Path.GetInvalidPathChars();
        return pathValues
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .SelectMany(value => value!.Split([Path.PathSeparator], StringSplitOptions.RemoveEmptyEntries))
            .Select(entry => Environment.ExpandEnvironmentVariables(entry.Trim().Trim('"')))
            .Where(entry => entry.Length > 0 && entry.IndexOfAny(invalidCharacters) < 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string? ReadRegistryPath(RegistryKey hive, string subKey)
    {
        try
        {
            using var key = hive.OpenSubKey(subKey);
            return key?.GetValue("Path", null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
        }
        catch (Exception exception) when (exception is SecurityException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
