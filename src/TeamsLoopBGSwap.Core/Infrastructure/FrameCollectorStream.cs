namespace TeamsLoopBGSwap.Core.Infrastructure;

public sealed class FrameCollectorStream(int frameSize, int maxFrames) : Stream
{
    private readonly List<byte[]> _frames = [];
    private byte[]? _current;
    private int _filled;

    public IReadOnlyList<byte[]> Frames => _frames;

    public override bool CanRead => false;

    public override bool CanSeek => false;

    public override bool CanWrite => true;

    public override long Length => ((long)_frames.Count * frameSize) + _filled;

    public override long Position
    {
        get => Length;
        set => throw new NotSupportedException();
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
        while (count > 0)
        {
            if (_current is null)
            {
                if (_frames.Count >= maxFrames)
                {
                    return;
                }

                _current = new byte[frameSize];
                _filled = 0;
            }

            var chunk = Math.Min(count, frameSize - _filled);
            Buffer.BlockCopy(buffer, offset, _current, _filled, chunk);
            _filled += chunk;
            offset += chunk;
            count -= chunk;
            if (_filled == frameSize)
            {
                _frames.Add(_current);
                _current = null;
                _filled = 0;
            }
        }
    }

    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Write(buffer, offset, count);
        return Task.CompletedTask;
    }

    public override void Flush()
    {
    }

    public override Task FlushAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();
}
