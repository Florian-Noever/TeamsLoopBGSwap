using System.Collections.Concurrent;
using System.IO.Abstractions;
using System.Security.Cryptography;
using TeamsLoopBGSwap.Core.Abstractions;

namespace TeamsLoopBGSwap.Core.Infrastructure;

public sealed class Sha256FileHasher(IFileSystem fileSystem) : IFileHasher
{
    private const int BufferSize = 1 << 16;
    private readonly ConcurrentDictionary<string, CachedHash> _cache = new(StringComparer.OrdinalIgnoreCase);

    public async Task<string> ComputeSha256Async(string path, CancellationToken cancellationToken = default)
    {
        var info = fileSystem.FileInfo.New(path);
        if (!info.Exists)
        {
            throw new FileNotFoundException("The file does not exist.", path);
        }

        if (_cache.TryGetValue(info.FullName, out var cached) && cached.Matches(info.Length, info.LastWriteTimeUtc))
        {
            return cached.Hash;
        }

        using var stream = fileSystem.FileStream.New(info.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, BufferSize, useAsync: true);
        using var sha = SHA256.Create();
        var buffer = new byte[BufferSize];
        int read;
        while ((read = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false)) > 0)
        {
            sha.TransformBlock(buffer, 0, read, null, 0);
        }

        sha.TransformFinalBlock(buffer, 0, 0);
        var hash = HexString.From(sha.Hash!);
        _cache[info.FullName] = new CachedHash(info.Length, info.LastWriteTimeUtc, hash);
        return hash;
    }

    public void Invalidate(string path) => _cache.TryRemove(fileSystem.Path.GetFullPath(path), out _);

    private sealed record CachedHash(long Length, DateTime LastWriteTimeUtc, string Hash)
    {
        public bool Matches(long length, DateTime lastWriteTimeUtc) => Length == length && LastWriteTimeUtc == lastWriteTimeUtc;
    }
}
