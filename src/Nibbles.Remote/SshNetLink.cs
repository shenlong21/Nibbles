using System.Net.Sockets;
using Nibbles.Core.Remote;
using Renci.SshNet;
using Renci.SshNet.Common;
using Renci.SshNet.Security;
using Renci.SshNet.Sftp;

namespace Nibbles.Remote;

/// <summary>
/// One SSH session with its SFTP channel over SSH.NET's <see cref="SftpClient"/>: the only place its types live. Every
/// failure leaves as a <see cref="RemoteFailure"/>. Nothing is written but through an open that never truncates (the
/// whole-file helpers and <c>FileMode.Create</c> are what <c>RemotePathRulesTests</c> keeps out of this folder), and SSH.NET's
/// logging is never set up, so no secret can reach one.
/// </summary>
public sealed class SshNetLink(Connection connection) : IRemoteLink
{
    private const int CopyBuffer = 81920;

    private SftpClient? client;
    /// <summary>What checks the host's key, for the login and for any later key exchange: the login without its secret, which
    /// is not held past the connect (a Reconnect asks for the login again).</summary>
    private RemoteLogin? hostCheck;
    private RemoteFailure? hostRefused;
    private bool? posixRename;
    private int dropped;
    private bool disposed;

    public string Home { get; private set; } = RemotePath.Root;

    private string Address => connection.Address;

    private bool IsUp => !disposed && client is { IsConnected: true };

    public event Action<RemoteFailure>? Dropped;

    public async Task ConnectAsync(RemoteLogin login, CancellationToken cancel = default)
    {
        hostCheck = login with { Secret = null };
        try
        {
            // Everything SSH.NET does here is blocking, and may wait on the person's answer: on the thread pool, never the UI's.
            await Task.Run(() => Connect(login), cancel);
        }
        catch (Exception failed) when (failed is not OperationCanceledException)
        {
            client?.Dispose();
            client = null;
            throw hostRefused ?? TranslateConnect(failed);
        }
    }

    public Task<IReadOnlyList<RemoteEntry>> ListAsync(string folder, CancellationToken cancel = default) => Run(async sftp =>
    {
        List<RemoteEntry> entries = [];
        await foreach (ISftpFile file in sftp.ListDirectoryAsync(folder, cancel))
        {
            if (file.Name is "." or "..")
            {
                continue;
            }
            string path = RemotePath.Combine(folder, file.Name);
            entries.Add(await EntryAsync(sftp, file.Name, path, file.Attributes, cancel));
        }
        return (IReadOnlyList<RemoteEntry>)entries;
    });

    public Task<RemoteEntry> StatAsync(string path, bool follow, CancellationToken cancel = default) => Run(async sftp =>
    {
        SftpFileAttributes attributes = follow
            ? await sftp.GetAttributesAsync(path, cancel)
            : await LinkStatAsync(sftp, path, cancel);
        return await EntryAsync(sftp, RemotePath.Name(path), path, attributes, cancel);
    });

    public Task<byte[]> ReadAsync(string path, long most, CancellationToken cancel = default) => Run(async sftp =>
    {
        SftpFileAttributes attributes = await sftp.GetAttributesAsync(path, cancel);
        if (attributes.Size > most)
        {
            throw TooLarge(path, most);
        }
        await using SftpFileStream stream = await sftp.OpenAsync(path, FileMode.Open, FileAccess.Read, cancel);
        using MemoryStream held = new();
        byte[] buffer = new byte[CopyBuffer];
        int count;
        while ((count = await stream.ReadAsync(buffer, cancel)) > 0)
        {
            // A file that grew since it was measured is still not read past what was agreed.
            if (held.Length + count > most)
            {
                throw TooLarge(path, most);
            }
            held.Write(buffer, 0, count);
        }
        return held.ToArray();
    });

    public Task WriteOverAsync(string path, ReadOnlyMemory<byte> bytes, CancellationToken cancel = default) => Run(async sftp =>
    {
        // Opened as it is, not created or truncated, so the file is never empty on the server: the new bytes go over the old
        // from the start, then the length is set to theirs (a size-only change: no owner is sent).
        await using SftpFileStream stream = await sftp.OpenAsync(path, FileMode.Open, FileAccess.Write, cancel);
        await stream.WriteAsync(bytes, cancel);
        await stream.FlushAsync(cancel);
        stream.SetLength(bytes.Length);
        return true;
    });

    public Task<string> CanonicalFolderAsync(string folder, CancellationToken cancel = default) => Run(async sftp =>
    {
        // Every other call takes an absolute path, so the moved working folder changes nothing else.
        await sftp.ChangeDirectoryAsync(folder, cancel);
        return sftp.WorkingDirectory;
    });

    public Task CreateNewAsync(string path, CancellationToken cancel = default) => Run(async sftp =>
    {
        try
        {
            await using SftpFileStream stream = await sftp.OpenAsync(path, FileMode.CreateNew, FileAccess.Write, cancel);
        }
        catch (SftpException failed) when (failed is not SftpPermissionDeniedException and not SftpPathNotFoundException)
        {
            // The server's refusal of an exclusive create has no name of its own: it is a clash if the name is there.
            if (await sftp.ExistsAsync(path, cancel))
            {
                throw new RemoteFailure(RemoteFailureKind.Exists, $"{path}: File exists", failed);
            }
            throw;
        }
        return true;
    });

    public Task WriteNewAsync(string path, ReadOnlyMemory<byte> bytes, CancellationToken cancel = default) => Run(async sftp =>
    {
        await using SftpFileStream stream = await sftp.OpenAsync(path, FileMode.Open, FileAccess.Write, cancel);
        await stream.WriteAsync(bytes, cancel);
        await stream.FlushAsync(cancel);
        return true;
    });

    public Task SetModeAsync(string path, int mode, CancellationToken cancel = default) => Run(async sftp =>
    {
        SftpFileAttributes attributes = await sftp.GetAttributesAsync(path, cancel);
        Apply(attributes, mode);
        try
        {
            // Only the permissions are changed since they were read, so only they are sent.
            await Task.Run(() => sftp.SetAttributes(path, attributes), cancel);
        }
        catch (SftpException failed) when (failed is not SftpPermissionDeniedException and not SftpPathNotFoundException
            && (mode & (RemoteEntry.SetUid | RemoteEntry.SetGid | RemoteEntry.Sticky)) != 0)
        {
            throw new RemoteFailure(RemoteFailureKind.Unsupported, failed.Message, failed);
        }
        return true;
    });

    public Task SetGroupAsync(string path, uint gid, CancellationToken cancel = default) => Run(async sftp =>
    {
        SftpFileAttributes attributes = await sftp.GetAttributesAsync(path, cancel);
        attributes.GroupId = unchecked((int)gid);
        await Task.Run(() => sftp.SetAttributes(path, attributes), cancel);
        return true;
    });

    public Task<bool> HasPosixRenameAsync(CancellationToken cancel = default) => Run(async sftp =>
    {
        if (posixRename is { } known)
        {
            return known;
        }
        // The extensions the server offered are private to the library, so it is asked by trying: the library refuses at once,
        // sending nothing, when the server did not offer posix-rename, and the server says there is no such file when it did.
        string probe = RemotePath.Combine(Home, $".nibbles-probe-{Guid.NewGuid():N}");
        try
        {
            await Task.Run(() => sftp.RenameFile(probe, probe + ".to", isPosix: true), cancel);
            posixRename = true;
        }
        catch (NotSupportedException)
        {
            posixRename = false;
        }
        catch (SftpPathNotFoundException)
        {
            posixRename = true;
        }
        catch (SftpPermissionDeniedException)
        {
            posixRename = true;
        }
        return posixRename.Value;
    });

    public Task SwapAsync(string from, string to, CancellationToken cancel = default) => Run(async sftp =>
    {
        // Only the synchronous call has the posix option: the asynchronous one would not replace what is there.
        await Task.Run(() => sftp.RenameFile(from, to, isPosix: true), cancel);
        return true;
    });

    public Task DeleteAsync(string path, CancellationToken cancel = default) => Run(async sftp =>
    {
        // SSH.NET works out the real path of what it is given first, which for a link is where it leads: its own delete would
        // take the target. A link is found in its folder's listing and removed from there, so it alone goes.
        if (await IsPlainAsync(sftp, path, cancel))
        {
            await sftp.DeleteFileAsync(path, cancel);
        }
        else
        {
            await (await ListedAsync(sftp, path, cancel)).DeleteAsync(cancel);
        }
        return true;
    });

    public Task RenameAsync(string from, string to, CancellationToken cancel = default) => Run(async sftp =>
    {
        // SFTP's rename does not replace, but a taken name is answered with a bare failure: look first, so it can be said.
        if (await ExistsNoFollowAsync(sftp, to, cancel))
        {
            throw new RemoteFailure(RemoteFailureKind.Exists, $"{to}: File exists");
        }
        // As for a delete: a link is renamed from its folder's listing, so the link moves and not what it leads to.
        if (await IsPlainAsync(sftp, from, cancel))
        {
            await sftp.RenameFileAsync(from, to, cancel);
        }
        else
        {
            ISftpFile found = await ListedAsync(sftp, from, cancel);
            await Task.Run(() => found.MoveTo(to), cancel);
        }
        return true;
    });

    public Task CreateFolderAsync(string path, CancellationToken cancel = default) => Run(async sftp =>
    {
        try
        {
            await sftp.CreateDirectoryAsync(path, cancel);
        }
        catch (SftpException failed) when (failed is not SftpPermissionDeniedException and not SftpPathNotFoundException)
        {
            // A refusal to make a folder that is there has no name of its own.
            if (await ExistsNoFollowAsync(sftp, path, cancel))
            {
                throw new RemoteFailure(RemoteFailureKind.Exists, $"{path}: File exists", failed);
            }
            throw;
        }
        return true;
    });

    public Task DeleteFolderAsync(string path, CancellationToken cancel = default) => Run(async sftp =>
    {
        await sftp.DeleteDirectoryAsync(path, cancel);
        return true;
    });

    public Task<IRemoteFile> OpenAsync(string path, RemoteOpen mode, CancellationToken cancel = default) => Run(async sftp =>
    {
        // Never FileMode.Create or Truncate: a file made by CreateNewAsync is opened as it is.
        SftpFileStream stream = mode == RemoteOpen.Read
            ? await sftp.OpenAsync(path, FileMode.Open, FileAccess.Read, cancel)
            : await sftp.OpenAsync(path, FileMode.Open, FileAccess.Write, cancel);
        return (IRemoteFile)new OpenFile(this, stream, mode == RemoteOpen.Read ? stream.Length : 0);
    });

    public void Dispose()
    {
        disposed = true;
        if (client is { } closing)
        {
            closing.ErrorOccurred -= OnError;
            closing.HostKeyReceived -= OnHostKey;
            closing.Dispose();
        }
    }

    /// <summary>The permissions as <c>chmod</c> reads them, from the library's separate flags.</summary>
    private static int ModeOf(SftpFileAttributes attributes) =>
        (attributes.OwnerCanRead ? 0x100 : 0) | (attributes.OwnerCanWrite ? 0x80 : 0) | (attributes.OwnerCanExecute ? 0x40 : 0)
        | (attributes.GroupCanRead ? 0x20 : 0) | (attributes.GroupCanWrite ? 0x10 : 0) | (attributes.GroupCanExecute ? 0x8 : 0)
        | (attributes.OthersCanRead ? 0x4 : 0) | (attributes.OthersCanWrite ? 0x2 : 0) | (attributes.OthersCanExecute ? 0x1 : 0)
        | (attributes.IsUIDBitSet ? RemoteEntry.SetUid : 0)
        | (attributes.IsGroupIDBitSet ? RemoteEntry.SetGid : 0)
        | (attributes.IsStickyBitSet ? RemoteEntry.Sticky : 0);

    private static void Apply(SftpFileAttributes attributes, int mode)
    {
        attributes.OwnerCanRead = (mode & 0x100) != 0;
        attributes.OwnerCanWrite = (mode & 0x80) != 0;
        attributes.OwnerCanExecute = (mode & 0x40) != 0;
        attributes.GroupCanRead = (mode & 0x20) != 0;
        attributes.GroupCanWrite = (mode & 0x10) != 0;
        attributes.GroupCanExecute = (mode & 0x8) != 0;
        attributes.OthersCanRead = (mode & 0x4) != 0;
        attributes.OthersCanWrite = (mode & 0x2) != 0;
        attributes.OthersCanExecute = (mode & 0x1) != 0;
        attributes.IsUIDBitSet = (mode & RemoteEntry.SetUid) != 0;
        attributes.IsGroupIDBitSet = (mode & RemoteEntry.SetGid) != 0;
        attributes.IsStickyBitSet = (mode & RemoteEntry.Sticky) != 0;
    }

    private static async Task<RemoteEntry> EntryAsync(SftpClient sftp, string name, string path, SftpFileAttributes attributes, CancellationToken cancel)
    {
        RemoteKind kind = attributes.IsSymbolicLink ? RemoteKind.Link : attributes.IsDirectory ? RemoteKind.Folder : RemoteKind.File;
        bool leadsToFolder = false;
        if (kind == RemoteKind.Link)
        {
            // stat follows the link: all that can be known of where it leads (its target's path cannot be read).
            try
            {
                leadsToFolder = (await sftp.GetAttributesAsync(path, cancel)).IsDirectory;
            }
            catch (SftpException)
            {
                // A link with nothing at its end leads nowhere: it is shown as a file.
            }
        }
        DateTimeOffset modified = new(DateTime.SpecifyKind(attributes.LastWriteTimeUtc, DateTimeKind.Utc));
        return new RemoteEntry(name, path, kind, ModeOf(attributes), unchecked((uint)attributes.UserId), unchecked((uint)attributes.GroupId),
            attributes.Size, modified.ToLocalTime(), leadsToFolder);
    }

    /// <summary>A file's attributes without following a link (<c>lstat</c>). SSH.NET's <c>Get</c> follows links, and its
    /// <c>lstat</c> is internal, but a folder's listing carries each entry's own attributes, so the file is found in the
    /// listing of the folder that holds it. Where that folder may be entered but not listed, all that can be had is the
    /// followed attributes.</summary>
    private static async Task<SftpFileAttributes> LinkStatAsync(SftpClient sftp, string path, CancellationToken cancel)
    {
        string folder = RemotePath.Parent(path);
        string name = RemotePath.Name(path);
        if (path == RemotePath.Root || name == RemotePath.Root)
        {
            return await sftp.GetAttributesAsync(path, cancel);
        }
        try
        {
            await foreach (ISftpFile file in sftp.ListDirectoryAsync(folder, cancel))
            {
                if (string.Equals(file.Name, name, StringComparison.Ordinal))
                {
                    return file.Attributes;
                }
            }
        }
        catch (SftpPermissionDeniedException)
        {
            return await sftp.GetAttributesAsync(path, cancel);
        }
        throw new SftpPathNotFoundException($"{path}: No such file");
    }

    /// <summary>Whether SSH.NET will act on exactly this path: it is its own real path, so it is no link and no link lies on the
    /// way to it. Where not (or where it cannot be told) the caller finds it in its folder's listing.</summary>
    private static async Task<bool> IsPlainAsync(SftpClient sftp, string path, CancellationToken cancel)
    {
        try
        {
            ISftpFile there = await sftp.GetAsync(path, cancel);
            return string.Equals(there.FullName, RemotePath.Normalize(path), StringComparison.Ordinal);
        }
        catch (SftpPathNotFoundException)
        {
            return false;
        }
    }

    /// <summary>An entry as its folder lists it, whose own name is never followed.</summary>
    private static async Task<ISftpFile> ListedAsync(SftpClient sftp, string path, CancellationToken cancel)
    {
        string name = RemotePath.Name(path);
        await foreach (ISftpFile file in sftp.ListDirectoryAsync(RemotePath.Parent(path), cancel))
        {
            if (string.Equals(file.Name, name, StringComparison.Ordinal))
            {
                return file;
            }
        }
        throw new SftpPathNotFoundException($"{path}: No such file");
    }

    /// <summary>Whether a name is there, a link counting as there whatever it leads to.</summary>
    private static async Task<bool> ExistsNoFollowAsync(SftpClient sftp, string path, CancellationToken cancel)
    {
        try
        {
            await LinkStatAsync(sftp, path, cancel);
            return true;
        }
        catch (SftpPathNotFoundException)
        {
            return false;
        }
    }

    private static RemoteFailure TooLarge(string path, long most) =>
        new(RemoteFailureKind.TooLarge, $"{path} is longer than {most} bytes");

    private void Connect(RemoteLogin asked)
    {
        Connection who = asked.Connection;
        ConnectionInfo info = new(who.Host, who.Port, who.User, Methods(asked, out Action forget));
        PreferKnownKeys(info, asked.KnownHosts.TypesFor(who.Host, who.Port));
        SftpClient made = new(info) { KeepAliveInterval = asked.KeepAlive };
        made.HostKeyReceived += OnHostKey;
        made.ErrorOccurred += OnError;
        client = made;
        try
        {
            made.Connect();
        }
        finally
        {
            // The login is over, done or not: the library keeps its methods for the connection's life, so what they held is let
            // go. A reconnect makes a new link that asks again.
            forget();
        }
        Home = made.WorkingDirectory;
    }

    private AuthenticationMethod[] Methods(RemoteLogin asked, out Action forget)
    {
        Connection who = asked.Connection;
        forget = () => { };
        if (who.KeyFile is { } keyPath)
        {
            return [new PrivateKeyAuthenticationMethod(who.User, OpenKey(asked, keyPath))];
        }
        string? secret = asked.Secret ?? asked.Ask($"{who.User}@{who.Host}'s password: ").GetAwaiter().GetResult();
        if (secret is null)
        {
            throw new RemoteFailure(RemoteFailureKind.Refused, "The login was cancelled.");
        }
        // The saved secret goes to one prompt, once, as the terminal's AskPass sends it: a wrong password is not sent again
        // by the second method.
        Answers answers = new(asked, secret);
        KeyboardInteractiveAuthenticationMethod interactive = new(who.User);
        interactive.AuthenticationPrompt += answers.OnPrompt;
        Forgetting password = new(new CountedPassword(who.User, secret, answers));
        forget = () =>
        {
            answers.Forget();
            password.Forget();
        };
        return [password, interactive];
    }

    private static PrivateKeyFile OpenKey(RemoteLogin asked, string keyPath)
    {
        string? passphrase = asked.Secret;
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                return passphrase is null ? new PrivateKeyFile(keyPath) : new PrivateKeyFile(keyPath, passphrase);
            }
            catch (SshPassPhraseNullOrEmptyException) when (attempt == 1)
            {
                passphrase = asked.Ask($"Enter passphrase for key '{keyPath}': ").GetAwaiter().GetResult()
                    ?? throw new RemoteFailure(RemoteFailureKind.Refused, "The login was cancelled.");
            }
            catch (SshException failed) when (failed is not SshPassPhraseNullOrEmptyException)
            {
                throw new RemoteFailure(RemoteFailureKind.Refused, $"The key file {keyPath} cannot be used: {failed.Message}", failed);
            }
        }
    }

    /// <summary>Asks the server for the key types already on file first, so a known server is checked against the key held
    /// for it, as ssh does; the others follow, for a server not known.</summary>
    private static void PreferKnownKeys(ConnectionInfo info, IReadOnlyList<string> known)
    {
        if (known.Count == 0)
        {
            return;
        }
        List<KeyValuePair<string, Func<byte[], KeyHostAlgorithm>>> all = [.. info.HostKeyAlgorithms];
        IEnumerable<KeyValuePair<string, Func<byte[], KeyHostAlgorithm>>> first = all
            .Where(algorithm => known.Contains(KeyType(algorithm.Key), StringComparer.Ordinal));
        List<KeyValuePair<string, Func<byte[], KeyHostAlgorithm>>> ordered = [.. first, .. all.Except(first)];
        info.HostKeyAlgorithms.Clear();
        foreach (KeyValuePair<string, Func<byte[], KeyHostAlgorithm>> algorithm in ordered)
        {
            info.HostKeyAlgorithms[algorithm.Key] = algorithm.Value;
        }
    }

    /// <summary>The key type a known hosts line names: the RSA signature variants all hold an <c>ssh-rsa</c> key.</summary>
    private static string KeyType(string algorithm) => algorithm.StartsWith("rsa-sha2-", StringComparison.Ordinal) ? "ssh-rsa" : algorithm;

    private void OnHostKey(object? sender, HostKeyEventArgs key)
    {
        if (hostCheck is not { } asked)
        {
            key.CanTrust = false;
            return;
        }
        try
        {
            // On the library's own thread, which may wait for the person's answer.
            asked.AcceptHostAsync(KeyType(key.HostKeyName), key.HostKey).GetAwaiter().GetResult();
            key.CanTrust = true;
        }
        catch (RemoteFailure refused)
        {
            hostRefused = refused;
            key.CanTrust = false;
        }
    }

    private void OnError(object? sender, ExceptionEventArgs error)
    {
        if (!disposed && Interlocked.Exchange(ref dropped, 1) == 0)
        {
            Dropped?.Invoke(new RemoteFailure(RemoteFailureKind.Dropped, error.Exception.Message, error.Exception));
        }
    }

    private async Task<T> Run<T>(Func<SftpClient, Task<T>> work)
    {
        if (disposed || client is not { IsConnected: true } sftp)
        {
            throw new RemoteFailure(RemoteFailureKind.Dropped, $"Disconnected from {connection.Address}.");
        }
        try
        {
            return await work(sftp);
        }
        catch (Exception failed) when (failed is not (OperationCanceledException or RemoteFailure))
        {
            throw Translate(failed, sftp.IsConnected);
        }
    }

    private static RemoteFailure Translate(Exception failed, bool connected) => failed switch
    {
        SftpPermissionDeniedException => new RemoteFailure(RemoteFailureKind.Denied, failed.Message, failed),
        SftpPathNotFoundException => new RemoteFailure(RemoteFailureKind.NotFound, failed.Message, failed),
        SftpException => new RemoteFailure(connected ? RemoteFailureKind.Failed : RemoteFailureKind.Dropped, failed.Message, failed),
        SshConnectionException or SshOperationTimeoutException or SocketException or ObjectDisposedException or IOException =>
            new RemoteFailure(RemoteFailureKind.Dropped, failed.Message, failed),
        _ => new RemoteFailure(connected ? RemoteFailureKind.Failed : RemoteFailureKind.Dropped, failed.Message, failed),
    };

    private static RemoteFailure TranslateConnect(Exception failed) => failed switch
    {
        RemoteFailure already => already,
        SshAuthenticationException => new RemoteFailure(RemoteFailureKind.Refused, failed.Message, failed),
        SshPassPhraseNullOrEmptyException => new RemoteFailure(RemoteFailureKind.Refused, failed.Message, failed),
        SshException when failed.Message.Contains("ubsystem", StringComparison.Ordinal) =>
            new RemoteFailure(RemoteFailureKind.NoSftp, "This server does not offer SFTP", failed),
        _ => new RemoteFailure(RemoteFailureKind.Unreachable, failed.Message, failed),
    };

    /// <summary>A file held open: each call is one request on the library's stream, its failures the link's own.</summary>
    private sealed class OpenFile(SshNetLink owner, SftpFileStream stream, long length) : IRemoteFile
    {
        public long Length { get; } = length;

        public async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancel = default)
        {
            Check();
            try
            {
                return await stream.ReadAsync(buffer, cancel);
            }
            catch (Exception failed) when (failed is not (OperationCanceledException or RemoteFailure))
            {
                throw Translate(failed, owner.IsUp);
            }
        }

        public async ValueTask WriteAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancel = default)
        {
            Check();
            try
            {
                await stream.WriteAsync(bytes, cancel);
            }
            catch (Exception failed) when (failed is not (OperationCanceledException or RemoteFailure))
            {
                throw Translate(failed, owner.IsUp);
            }
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                await stream.DisposeAsync();
            }
            catch (Exception failed) when (failed is not OperationCanceledException)
            {
                // A handle closed after its link went has nothing to flush to: only a live link's failure is the caller's.
                if (owner.IsUp)
                {
                    throw failed is RemoteFailure ? failed : Translate(failed, true);
                }
            }
        }

        private void Check()
        {
            if (!owner.IsUp)
            {
                throw new RemoteFailure(RemoteFailureKind.Dropped, $"Disconnected from {owner.Address}.");
            }
        }
    }

    /// <summary>The saved secret, whether it has gone to a prompt yet, and the answers to a keyboard-interactive login.</summary>
    private sealed class Answers
    {
        private RemoteLogin? login;
        private string? saved;
        private int taken;

        public Answers(RemoteLogin asked, string secret)
        {
            login = asked;
            saved = secret;
        }

        public bool Take() => Interlocked.Exchange(ref taken, 1) == 0;

        /// <summary>Lets go of the login and its secret once the login is over.</summary>
        public void Forget()
        {
            login = null;
            saved = null;
        }

        public void OnPrompt(object? sender, AuthenticationPromptEventArgs prompts)
        {
            RemoteLogin asked = login ?? throw new RemoteFailure(RemoteFailureKind.Refused, "The login is over.");
            foreach (AuthenticationPrompt prompt in prompts.Prompts)
            {
                // The saved password goes only to a prompt for the password, and only the first time; anything else (a code)
                // is the person's to answer.
                prompt.Response = Ssh.IsPasswordPrompt(prompt.Request) && Take() && saved is { } password
                    ? password
                    : asked.Ask(prompt.Request).GetAwaiter().GetResult() ?? string.Empty;
            }
        }
    }

    /// <summary>Holds a login method only while the login lasts: the library keeps the method, and the password it was made
    /// with, as long as the connection.</summary>
    private sealed class Forgetting(AuthenticationMethod inner) : AuthenticationMethod(inner.Username)
    {
        private AuthenticationMethod? held = inner;

        public override string Name { get; } = inner.Name;

        public override AuthenticationResult Authenticate(Session session) =>
            (held ?? throw new RemoteFailure(RemoteFailureKind.Refused, "The login is over.")).Authenticate(session);

        public void Forget() => held = null;
    }

    /// <summary>The password method, which marks the secret as sent when it tries it, so keyboard-interactive does not send
    /// it again.</summary>
    private sealed class CountedPassword(string user, string secret, Answers answers) : PasswordAuthenticationMethod(user, secret)
    {
        public override AuthenticationResult Authenticate(Session session)
        {
            answers.Take();
            return base.Authenticate(session);
        }
    }
}
