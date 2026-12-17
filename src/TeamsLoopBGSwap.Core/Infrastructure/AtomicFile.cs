using System.IO.Abstractions;

namespace TeamsLoopBGSwap.Core.Infrastructure;

internal static class AtomicFile
{
    public static void WriteAllText(IFileSystem fileSystem, string path, string contents)
    {
        var directory = fileSystem.Path.GetDirectoryName(path);
        if (directory is { Length: > 0 })
        {
            fileSystem.Directory.CreateDirectory(directory);
        }

        var temporaryPath = path + ".tmp";
        fileSystem.File.WriteAllText(temporaryPath, contents);
        if (fileSystem.File.Exists(path))
        {
            fileSystem.File.Replace(temporaryPath, path, null, ignoreMetadataErrors: true);
        }
        else
        {
            fileSystem.File.Move(temporaryPath, path);
        }
    }
}
