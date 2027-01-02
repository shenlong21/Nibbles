using System.Text;

namespace Nibbles.Core.Programs;

/// <summary>One stream of a program that is run to its end, read on a thread of its own: on the pool, other work could hold the
/// reading up until the text was given up as never coming. Once the program has ended it tells text Nibbles has not got round to
/// from a stream that something left behind holds open (<see cref="Look"/>).</summary>
internal sealed class ProgramOutput(Stream stream, Encoding encoding)
{
    /// <summary>The looks in a row that find the same read still waiting before nothing more is thought to come.</summary>
    public const int Looks = 10;

    private readonly Pipe pipe = new(stream);
    private int seen = -1;
    private int still;

    /// <summary>Reads to the stream's end, or until <paramref name="take"/>, called on the reading thread, says it wants no
    /// more. The stream is then left open: closed, it would break under what still writes to it.</summary>
    public Task ReadAsync(Func<ReadOnlySpan<char>, bool> take) =>
        Task.Factory.StartNew(() => Read(take), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    /// <summary>The program has ended: all it wrote is in the stream by now.</summary>
    public void ProgramEnded() => pipe.ProgramEnded = true;

    /// <summary>Looks, a while after the last look, whether all the program wrote has been taken: the stream has been emptied
    /// since its end, or has had nothing to give for <see cref="Looks"/> looks. A reader that has not begun, or is busy with
    /// what it read, is neither.</summary>
    public bool Look()
    {
        int reading = pipe.Waiting;
        still = reading >= 0 && reading == seen ? still + 1 : 0;
        seen = reading;
        return pipe.Emptied || still >= Looks;
    }

    private void Read(Func<ReadOnlySpan<char>, bool> take)
    {
        try
        {
            // Not disposed, which would close the stream.
            StreamReader reader = new(pipe, encoding, detectEncodingFromByteOrderMarks: true, Pipe.Room, leaveOpen: true);
            char[] read = new char[4096];
            for (int count; (count = reader.Read(read)) > 0;)
            {
                if (!take(read.AsSpan(0, count)))
                {
                    return;
                }
            }
            stream.Dispose();
        }
        catch (Exception failed) when (failed is IOException or ObjectDisposedException)
        {
            // The pipe was let go of.
        }
    }

    /// <summary>The stream, with note taken of each read of it.</summary>
    private sealed class Pipe(Stream stream) : Stream
    {
        /// <summary>The bytes a reader of it has room for. It is given one less at most: one given all it asked for may read
        /// again before it hands on what it has, and that read may wait for ever.</summary>
        public const int Room = 8192;

        private volatile bool programEnded;
        private volatile bool emptied;
        private volatile int waiting = -1;
        private bool lastEmptied;
        private int reads;

        public bool ProgramEnded
        {
            set => programEnded = value;
        }

        /// <summary>Whether a read begun after the program's end left nothing in the stream, and what it gave was taken.</summary>
        public bool Emptied => emptied;

        /// <summary>The number of the read that waits; -1 where none does.</summary>
        public int Waiting => waiting;

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

        public override int Read(Span<byte> buffer)
        {
            // The reader comes back once it has handed on what the last read gave, and not before.
            emptied |= lastEmptied;
            bool after = programEnded;
            Span<byte> room = buffer.Length < Room ? buffer : buffer[..(Room - 1)];
            waiting = reads++;
            int count = stream.Read(room);
            waiting = -1;
            lastEmptied = after && count < room.Length;
            return count;
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
