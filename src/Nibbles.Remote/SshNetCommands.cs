using System.Net.Sockets;
using System.Text;
using Nibbles.Core.Remote;
using Renci.SshNet;
using Renci.SshNet.Common;

namespace Nibbles.Remote;

/// <summary>
/// One SSH login that runs commands, over SSH.NET's <see cref="SshClient"/>: the second login that sudo needs, since the SFTP
/// login cannot run one. Every failure leaves as a <see cref="RemoteFailure"/>. A command's input goes through
/// <see cref="SshCommand.CreateInputStream"/>, which is closed so the command sees the end of input; SSH.NET sends that end only
/// after a byte was written, so a command with no input is told to read none (<c>&lt;/dev/null</c> on its end, so the line is
/// one simple command, as every sudo line is). SSH.NET's logging is never
/// set up, so no input can reach one.
/// </summary>
public sealed class SshNetCommands(Connection connection) : IRemoteCommands
{
    private const string NoInput = " </dev/null";

    /// <summary>What is read of a command's errors: more is not its words.</summary>
    private const long SmallErrors = 64 * 1024;

    private readonly SshNetLogin login = new();
    private SshClient? client;
    private int dropped;
    private bool disposed;

    public event Action<RemoteFailure>? Dropped;

    public async Task ConnectAsync(RemoteLogin asked, CancellationToken cancel = default)
    {
        try
        {
            // Everything SSH.NET does here is blocking, and may wait on the person's answer: on the thread pool, never the UI's.
            await Task.Run(() => Connect(asked), cancel);
        }
        catch (Exception failed) when (failed is not OperationCanceledException)
        {
            client?.Dispose();
            client = null;
            throw login.Translate(failed);
        }
    }

    public async Task<RemoteCommandResult> RunAsync(string line, ReadOnlyMemory<byte> input, long most, CancellationToken cancel = default)
    {
        if (disposed || client is not { IsConnected: true } ssh)
        {
            throw new RemoteFailure(RemoteFailureKind.Dropped, $"Disconnected from {connection.Address}.");
        }
        try
        {
            using SshCommand command = ssh.CreateCommand(input.IsEmpty ? line + NoInput : line);
            Task running = command.ExecuteAsync(cancel);
            if (!input.IsEmpty)
            {
                await using Stream stdin = command.CreateInputStream();
                await stdin.WriteAsync(input, cancel);
                await stdin.FlushAsync(cancel);
            }
            await running;
            byte[] output = await ReadAsync(command.OutputStream, most, cancel);
            string errors = Encoding.UTF8.GetString(await ReadAsync(command.ExtendedOutputStream, SmallErrors, cancel));
            return new RemoteCommandResult(command.ExitStatus ?? -1, output, errors);
        }
        catch (Exception failed) when (failed is not (OperationCanceledException or RemoteFailure))
        {
            throw Translate(failed, ssh.IsConnected);
        }
    }

    public void Dispose()
    {
        disposed = true;
        if (client is { } closing)
        {
            closing.ErrorOccurred -= OnError;
            login.Unwatch(closing);
            closing.Dispose();
        }
    }

    private static async Task<byte[]> ReadAsync(Stream stream, long most, CancellationToken cancel)
    {
        using MemoryStream held = new();
        byte[] buffer = new byte[81920];
        int count;
        while ((count = await stream.ReadAsync(buffer, cancel)) > 0)
        {
            if (held.Length + count > most)
            {
                throw new RemoteFailure(RemoteFailureKind.TooLarge, $"The command said more than {most} bytes");
            }
            held.Write(buffer, 0, count);
        }
        return held.ToArray();
    }

    private void Connect(RemoteLogin asked)
    {
        ConnectionInfo info = login.Prepare(asked, out Action forget);
        SshClient made = new(info) { KeepAliveInterval = asked.KeepAlive };
        login.Watch(made);
        made.ErrorOccurred += OnError;
        client = made;
        try
        {
            made.Connect();
        }
        finally
        {
            // The login is over, done or not: the library keeps its methods for the connection's life, so what they held is let go.
            forget();
        }
    }

    private void OnError(object? sender, ExceptionEventArgs error)
    {
        if (!disposed && Interlocked.Exchange(ref dropped, 1) == 0)
        {
            Dropped?.Invoke(new RemoteFailure(RemoteFailureKind.Dropped, error.Exception.Message, error.Exception));
        }
    }

    private static RemoteFailure Translate(Exception failed, bool connected) => failed switch
    {
        SshConnectionException or SshOperationTimeoutException or SocketException or ObjectDisposedException or IOException =>
            new RemoteFailure(RemoteFailureKind.Dropped, failed.Message, failed),
        _ => new RemoteFailure(connected ? RemoteFailureKind.Failed : RemoteFailureKind.Dropped, failed.Message, failed),
    };
}
