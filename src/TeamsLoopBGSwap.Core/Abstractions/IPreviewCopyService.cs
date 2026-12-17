namespace TeamsLoopBGSwap.Core.Abstractions;

public interface IPreviewCopyService
{
    Task<string> GetPreviewCopyAsync(string path, CancellationToken cancellationToken = default);
}
