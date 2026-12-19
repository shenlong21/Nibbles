using System.Globalization;

namespace Nibbles.Core.Remote;

/// <summary>Why something on the server failed. The words with it are the server's own, or ssh's where it has them.</summary>
public enum RemoteFailureKind
{
    /// <summary>The server refused the login: a wrong password, a key not accepted, a user not allowed.</summary>
    Refused,

    /// <summary>The person was asked about a server not seen before, and said no.</summary>
    HostUnknownDeclined,

    /// <summary>The server's key is not the one on file, or is revoked: refused, as ssh refuses it.</summary>
    HostChanged,

    /// <summary>The server could not be reached or did not answer.</summary>
    Unreachable,

    /// <summary>The server has no SFTP (a router, a switch): the terminal is the way in.</summary>
    NoSftp,

    /// <summary>The session ended while it was in use.</summary>
    Dropped,

    /// <summary>The server says the user may not.</summary>
    Denied,

    /// <summary>There is no such file or folder.</summary>
    NotFound,

    /// <summary>The name is taken: a new file cannot be made over it.</summary>
    Exists,

    /// <summary>The library or the server cannot do what was asked (a mode bit, for one).</summary>
    Unsupported,

    /// <summary>The file is longer than was agreed to read.</summary>
    TooLarge,

    /// <summary>What the server holds is not what was written.</summary>
    Mismatch,

    /// <summary>Anything else the server answered, or a library's fault.</summary>
    Failed,
}

/// <summary>The one exception everything on the server comes back as: a kind, and words that can be shown as they are.</summary>
public class RemoteFailure(RemoteFailureKind kind, string words, Exception? inner = null) : Exception(words, inner)
{
    public RemoteFailureKind Kind { get; } = kind;
}

/// <summary>A server's key, with what a person needs to decide whether to trust it.</summary>
/// <param name="Host">The name asked for.</param>
/// <param name="Port">The port asked for.</param>
/// <param name="Type">The key's type, as in a known hosts line (<c>ssh-ed25519</c>).</param>
/// <param name="Fingerprint">Its SHA-256, as <c>ssh</c> shows it.</param>
/// <param name="Key">The key itself.</param>
public sealed record HostKeyQuestion(string Host, int Port, string Type, string Fingerprint, byte[] Key);

/// <summary>What a login needs, given by the one that asks for it. Nothing here is written anywhere: the secret is held only
/// for the login.</summary>
/// <param name="Connection">Whom to log in to.</param>
/// <param name="Secret">The saved password, or the key file's passphrase; null where none is saved.</param>
/// <param name="Ask">Asks the person for what only they can say (a code, a passphrase not saved); null is a refusal.</param>
/// <param name="Trust">Asks whether to trust a server not seen before: true to trust it and add it to the known hosts.</param>
/// <param name="KnownHosts">What is trusted already.</param>
/// <param name="KeepAlive">How often the link makes itself heard while it is open, so an idle session is not dropped.</param>
public sealed record RemoteLogin(
    Connection Connection,
    string? Secret,
    Func<string, Task<string?>> Ask,
    Func<HostKeyQuestion, Task<bool>> Trust,
    KnownHosts KnownHosts,
    TimeSpan KeepAlive)
{
    /// <summary>What a link does with the key a server shows, as <c>ssh</c> does: a known key goes on, an unknown one is asked
    /// about once and added on yes, and a changed or revoked one is refused with no question.</summary>
    /// <exception cref="RemoteFailure">Refused: <see cref="RemoteFailureKind.HostChanged"/> or
    /// <see cref="RemoteFailureKind.HostUnknownDeclined"/>.</exception>
    public async Task AcceptHostAsync(string type, byte[] key)
    {
        string host = Connection.Host;
        int port = Connection.Port;
        HostKeyCheck check = KnownHosts.Check(host, port, type, key);
        switch (check.Status)
        {
            case HostKeyStatus.Known:
                return;
            case HostKeyStatus.Changed:
                throw new RemoteFailure(RemoteFailureKind.HostChanged,
                    "WARNING: REMOTE HOST IDENTIFICATION HAS CHANGED! It is possible that someone is doing something nasty. " +
                    $"The {type} key of {host} is not the one in {check.File}:{check.Line.ToString(CultureInfo.InvariantCulture)}. " +
                    "Host key verification failed.");
            case HostKeyStatus.Revoked:
                throw new RemoteFailure(RemoteFailureKind.HostChanged,
                    $"The {type} key of {host} is revoked in {check.File}:{check.Line.ToString(CultureInfo.InvariantCulture)}. " +
                    "Host key verification failed.");
            default:
                HostKeyQuestion question = new(host, port, type, KnownHosts.Fingerprint(key), key);
                if (!await Trust(question))
                {
                    throw new RemoteFailure(RemoteFailureKind.HostUnknownDeclined, "Host key verification failed: the server was not trusted.");
                }
                KnownHosts.Add(host, port, type, key);
                return;
        }
    }
}

/// <summary>Makes the links, one for each login. The App gives the SSH.NET one, a test its fake.</summary>
public interface IRemoteLinks
{
    IRemoteLink Make(Connection connection);

    /// <summary>Makes the login that runs commands, which only the sudo save uses (a rule test keeps its callers to that).</summary>
    IRemoteCommands MakeCommands(Connection connection);
}

/// <summary>What a command that ran said.</summary>
/// <param name="Exit">The command's exit status.</param>
/// <param name="Output">Its standard output, as bytes.</param>
/// <param name="Errors">Its standard error, as text.</param>
public sealed record RemoteCommandResult(int Exit, byte[] Output, string Errors);

/// <summary>
/// One SSH login with a command channel: SSH.NET's SFTP login cannot run a command, so a command is a second login. Every
/// failure is a <see cref="RemoteFailure"/>. One call at a time: <see cref="RemoteSession.RunWithCommandsAsync"/> runs them so.
/// </summary>
public interface IRemoteCommands : IDisposable
{
    /// <summary>The login ended without being asked to. Raised once.</summary>
    event Action<RemoteFailure>? Dropped;

    /// <summary>Logs in: one authentication, the host key checked as the link's is.</summary>
    Task ConnectAsync(RemoteLogin login, CancellationToken cancel = default);

    /// <summary>Runs one command line and gives what it said. <paramref name="input"/> is its standard input, then the end of
    /// input; where it is empty the command has no input at all (the line is one simple command, which has the input of /dev/null added). <see cref="RemoteFailureKind.TooLarge"/> where the output is
    /// longer than <paramref name="most"/>.</summary>
    Task<RemoteCommandResult> RunAsync(string line, ReadOnlyMemory<byte> input, long most, CancellationToken cancel = default);
}

/// <summary>
/// One SSH session with its SFTP channel: the seam over SSH.NET, which only <c>Nibbles.Remote</c> takes. Every path is
/// absolute and POSIX. Every failure is a <see cref="RemoteFailure"/>. One call at a time: <see cref="RemoteSession"/> runs
/// them so.
/// </summary>
public interface IRemoteLink : IDisposable
{
    /// <summary>The user's home folder, where the SFTP session starts. Known once connected.</summary>
    string Home { get; }

    /// <summary>The session ended without being asked to: the connection went, or the server closed it. Raised once.</summary>
    event Action<RemoteFailure>? Dropped;

    /// <summary>Logs in: one authentication, and the SFTP channel.</summary>
    Task ConnectAsync(RemoteLogin login, CancellationToken cancel = default);

    /// <summary>What a folder holds, without <c>.</c> and <c>..</c>, in no order. A link says whether it leads to a folder.</summary>
    Task<IReadOnlyList<RemoteEntry>> ListAsync(string folder, CancellationToken cancel = default);

    /// <summary>One file looked at: <c>lstat</c> where <paramref name="follow"/> is false (a link is a link), <c>stat</c>
    /// through a link where it is true. Gives its kind, mode with the special bits, owner, group, size and time.</summary>
    Task<RemoteEntry> StatAsync(string path, bool follow, CancellationToken cancel = default);

    /// <summary>A file's bytes, read through a link if it is one. <see cref="RemoteFailureKind.TooLarge"/> where it is longer
    /// than <paramref name="most"/>, before anything is read.</summary>
    Task<byte[]> ReadAsync(string path, long most, CancellationToken cancel = default);

    /// <summary>Writes over a file that is there, in place, and never empties it first: opens it without truncating, writes
    /// from the start, then sets its length to <paramref name="bytes"/>'s. A link is followed.</summary>
    Task WriteOverAsync(string path, ReadOnlyMemory<byte> bytes, CancellationToken cancel = default);

    /// <summary>A folder's real path, links followed.</summary>
    Task<string> CanonicalFolderAsync(string folder, CancellationToken cancel = default);

    /// <summary>Makes an empty file, exclusively. <see cref="RemoteFailureKind.Denied"/> where the folder may not be written,
    /// <see cref="RemoteFailureKind.Exists"/> on a clash.</summary>
    Task CreateNewAsync(string path, CancellationToken cancel = default);

    /// <summary>Writes the empty file just made with <see cref="CreateNewAsync"/>.</summary>
    Task WriteNewAsync(string path, ReadOnlyMemory<byte> bytes, CancellationToken cancel = default);

    /// <summary>Sets a file's whole mode, setuid, setgid and sticky included (<see cref="RemoteEntry.Mode"/>).
    /// <see cref="RemoteFailureKind.Unsupported"/> where a bit cannot be set.</summary>
    Task SetModeAsync(string path, int mode, CancellationToken cancel = default);

    /// <summary>Gives a file to a group. <see cref="RemoteFailureKind.Denied"/> where the user is not in it.</summary>
    Task SetGroupAsync(string path, uint gid, CancellationToken cancel = default);

    /// <summary>Whether the server swaps a file over another in one step (OpenSSH's <c>posix-rename</c>). Asked of the server
    /// once a session, and kept.</summary>
    Task<bool> HasPosixRenameAsync(CancellationToken cancel = default);

    /// <summary>Puts <paramref name="from"/> in place of <paramref name="to"/>, in one step.</summary>
    Task SwapAsync(string from, string to, CancellationToken cancel = default);

    /// <summary>Removes a file, or a link (the link alone: what it points to is never touched).</summary>
    Task DeleteAsync(string path, CancellationToken cancel = default);

    /// <summary>Renames <paramref name="from"/> to <paramref name="to"/> and never replaces what is at <paramref name="to"/>:
    /// the new name is looked at first. <see cref="RemoteFailureKind.Exists"/> where it is taken,
    /// <see cref="RemoteFailureKind.NotFound"/> where the source is gone, <see cref="RemoteFailureKind.Denied"/> or
    /// <see cref="RemoteFailureKind.Failed"/> with the server's words.</summary>
    Task RenameAsync(string from, string to, CancellationToken cancel = default);

    /// <summary>Makes a folder. <see cref="RemoteFailureKind.Exists"/>, <see cref="RemoteFailureKind.Denied"/> or
    /// <see cref="RemoteFailureKind.NotFound"/> (no parent).</summary>
    Task CreateFolderAsync(string path, CancellationToken cancel = default);

    /// <summary>Removes an empty folder. <see cref="RemoteFailureKind.Denied"/>, <see cref="RemoteFailureKind.NotFound"/> or
    /// <see cref="RemoteFailureKind.Failed"/> (not empty: something appeared).</summary>
    Task DeleteFolderAsync(string path, CancellationToken cancel = default);

    /// <summary>Opens a file for pieces to be read or written, one call a piece. A write handle opens a file just made with
    /// <see cref="CreateNewAsync"/>, never truncating it.</summary>
    Task<IRemoteFile> OpenAsync(string path, RemoteOpen mode, CancellationToken cancel = default);
}

/// <summary>How <see cref="IRemoteLink.OpenAsync"/> opens a file.</summary>
public enum RemoteOpen
{
    /// <summary>For reading, through a link if it is one.</summary>
    Read,

    /// <summary>For writing a file just made by <see cref="IRemoteLink.CreateNewAsync"/>: opened as it is, not truncated.</summary>
    WriteMade,
}

/// <summary>An open file on the server, used a piece at a time. Used after its link dropped, it fails with
/// <see cref="RemoteFailureKind.Dropped"/>. Closing it is <see cref="IAsyncDisposable.DisposeAsync"/>.</summary>
public interface IRemoteFile : IAsyncDisposable
{
    /// <summary>The file's length when it was opened.</summary>
    long Length { get; }

    /// <summary>Reads up to the buffer's length from where the last read ended; 0 at the end.</summary>
    ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancel = default);

    /// <summary>Writes after what was written before.</summary>
    ValueTask WriteAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancel = default);
}
