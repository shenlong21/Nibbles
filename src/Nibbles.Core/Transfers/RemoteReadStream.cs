using Nibbles.Core.Remote;

namespace Nibbles.Core.Transfers;

/// <summary>A file on the server read as a stream, one piece to a <see cref="RemoteSession.RunAsync{T}"/>, so the session is
/// free to others between pieces. It is opened by the first read and closed by <see cref="DisposeAsync"/>: use it with
/// <c>await using</c>, there is no synchronous way to close it.</summary>
public sealed class RemoteReadStream(RemoteSession session, string path) : Stream
{
    private IRemoteFile? file;

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancel = default)
    {
        IRemoteFile open = file ??= await session.RunAsync(link => link.OpenAsync(path, RemoteOpen.Read, cancel), cancel);
        return await session.RunAsync(_ => open.ReadAsync(buffer, cancel).AsTask(), cancel);
    }

    public override async ValueTask DisposeAsync()
    {
        IRemoteFile? open = file;
        file = null;
        if (open is not null)
        {
            try
            {
                await session.RunAsync(_ => open.DisposeAsync().AsTask());
            }
            catch (RemoteFailure)
            {
                // The link is gone: there is no handle left to close.
            }
        }
        await base.DisposeAsync();
    }

    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException("Read it with ReadAsync.");

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
