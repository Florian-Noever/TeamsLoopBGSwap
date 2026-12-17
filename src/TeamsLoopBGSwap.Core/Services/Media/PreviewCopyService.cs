using System.IO.Abstractions;
using Microsoft.Extensions.Logging;
using TeamsLoopBGSwap.Core.Abstractions;

namespace TeamsLoopBGSwap.Core.Services.Media;

public sealed class PreviewCopyService(IFileSystem fileSystem, IAppPaths paths, ILogger<PreviewCopyService> logger) : IPreviewCopyService
{
    private const int BufferSize = 1 << 16;
    private const int CachedCopies = 16;

    public async Task<string> GetPreviewCopyAsync(string path, CancellationToken cancellationToken = default)
    {
        var file = fileSystem.FileInfo.New(path);
        if (!file.Exists)
        {
            throw new FileNotFoundException("The video to preview does not exist.", path);
        }

        var copyPath = fileSystem.Path.Combine(paths.PreviewCacheFolder, CacheFolder.KeyFor(file, "preview") + file.Extension);
        if (fileSystem.File.Exists(copyPath))
        {
            return copyPath;
        }

        fileSystem.Directory.CreateDirectory(paths.PreviewCacheFolder);
        var partialPath = copyPath + ".partial";
        using (var source = fileSystem.FileStream.New(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, BufferSize, useAsync: true))
        using (var target = fileSystem.FileStream.New(partialPath, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, useAsync: true))
        {
            await source.CopyToAsync(target, BufferSize, cancellationToken).ConfigureAwait(false);
        }

        if (fileSystem.File.Exists(copyPath))
        {
            fileSystem.File.Delete(partialPath);
        }
        else
        {
            fileSystem.File.Move(partialPath, copyPath);
        }

        CacheFolder.Trim(fileSystem, paths.PreviewCacheFolder, "*" + file.Extension, CachedCopies, copyPath, logger);
        return copyPath;
    }
}
