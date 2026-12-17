namespace TeamsLoopBGSwap.Core.Abstractions;

public interface IFileHasher
{
    Task<string> ComputeSha256Async(string path, CancellationToken cancellationToken = default);

    void Invalidate(string path);
}
