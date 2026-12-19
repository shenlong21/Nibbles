namespace Nibbles.Core.Remote;

/// <summary>Where a session is.</summary>
public enum RemoteState
{
    Connecting,
    Connected,

    /// <summary>Not logged in: the login failed, or the session dropped. It stays so until <see cref="RemoteSession.ReconnectAsync"/>.</summary>
    Disconnected,
}

/// <summary>
/// The sessions of one window, one a connection: the page and every file open from the same server share it, so listing,
/// opening and saving make no new login (an alert for each login is what a server's owner sees). It is counted by its holders
/// and closed when the last lets go. Nothing here logs in again by itself: the first <see cref="Acquire"/> and
/// <see cref="RemoteSession.ReconnectAsync"/> alone do, each once.
/// </summary>
public sealed class RemoteSessions(IRemoteLinks links, Func<Connection, Task<RemoteLogin?>> login, TimeSpan? keepAlive = null) : IDisposable
{
    private readonly Lock sync = new();
    private readonly Dictionary<Guid, RemoteSession> open = [];
    private readonly TimeSpan keepAlive = keepAlive ?? RemoteTiming.KeepAlive;

    /// <summary>The connection's session, made and logged in on the first call, and counted as held once more. It is
    /// <see cref="RemoteState.Connecting"/> on return; <see cref="RemoteSession.Ready"/> is done when the login ends. Every
    /// <see cref="Acquire"/> is paired with a <see cref="Release"/>.</summary>
    /// <param name="connection">The connection; where a session is open already, the one it logs in with next time.</param>
    public RemoteSession Acquire(Connection connection)
    {
        RemoteSession session;
        lock (sync)
        {
            if (open.TryGetValue(connection.Id, out RemoteSession? existing))
            {
                existing.Connection = connection;
                existing.Holders++;
                return existing;
            }
            session = new RemoteSession(connection, links, login, keepAlive) { Holders = 1 };
            open[connection.Id] = session;
        }
        session.Start();
        return session;
    }

    /// <summary>Lets go of a session; the last to do so closes it.</summary>
    public void Release(RemoteSession session)
    {
        lock (sync)
        {
            if (--session.Holders > 0)
            {
                return;
            }
            if (open.TryGetValue(session.Connection.Id, out RemoteSession? held) && ReferenceEquals(held, session))
            {
                open.Remove(session.Connection.Id);
            }
        }
        session.Close();
    }

    /// <summary>The session open for a connection, or null.</summary>
    public RemoteSession? Find(Guid connection)
    {
        lock (sync)
        {
            return open.GetValueOrDefault(connection);
        }
    }

    public void Dispose()
    {
        RemoteSession[] all;
        lock (sync)
        {
            all = [.. open.Values];
            open.Clear();
        }
        foreach (RemoteSession session in all)
        {
            session.Close();
        }
    }
}

/// <summary>
/// One connection's session with its server. Its operations run one at a time, so SFTP requests are never interleaved, and
/// wait for the login if it is still going. On a session that is not connected they fail at once with why, and never log in.
/// <see cref="Changed"/> is raised on whatever thread the change happened on: a window brings it to its own.
/// </summary>
public sealed class RemoteSession
{
    private readonly IRemoteLinks links;
    private readonly Func<Connection, Task<RemoteLogin?>> loginFor;
    private readonly TimeSpan keepAlive;
    private readonly Lock sync = new();
    private readonly SemaphoreSlim one = new(1, 1);
    private IRemoteLink? link;
    private IRemoteCommands? commands;
    private CancellationTokenSource? attempt;
    private Task<UserNames>? names;
    private bool closed;

    internal RemoteSession(Connection connection, IRemoteLinks links, Func<Connection, Task<RemoteLogin?>> login, TimeSpan keepAlive)
    {
        Connection = connection;
        this.links = links;
        loginFor = login;
        this.keepAlive = keepAlive;
        Ready = Task.CompletedTask;
    }

    /// <summary>Whom it is logged in to; an edited connection is used from the next login.</summary>
    public Connection Connection { get; internal set; }

    public RemoteState State { get; private set; } = RemoteState.Connecting;

    /// <summary>Why it is <see cref="RemoteState.Disconnected"/>, or null.</summary>
    public RemoteFailure? Failure { get; private set; }

    /// <summary>The user's home folder on the server, once connected.</summary>
    public string Home { get; private set; } = RemotePath.Root;

    /// <summary>How many hold it: the page, and each file open from it.</summary>
    public int Holders { get; internal set; }

    /// <summary>Done when the login in hand has ended, well or not (see <see cref="State"/>); it never faults.</summary>
    public Task Ready { get; private set; }

    /// <summary>The state or the reason changed.</summary>
    public event Action? Changed;

    /// <summary>Logs in once more after a failed login or a drop. It is one login. Where the session is not disconnected, it
    /// is the login in hand.</summary>
    public Task ReconnectAsync()
    {
        lock (sync)
        {
            if (closed || State != RemoteState.Disconnected)
            {
                return Ready;
            }
        }
        Start();
        return Ready;
    }

    /// <summary>Runs one operation on the link, after those before it and the login. Fails at once with the reason where
    /// the session is not connected. A drop in it is the session's drop.</summary>
    /// <exception cref="RemoteFailure">The operation's own, or why the session is not connected.</exception>
    public async Task<T> RunAsync<T>(Func<IRemoteLink, Task<T>> work, CancellationToken cancel = default)
    {
        Task ready;
        lock (sync)
        {
            ready = Ready;
        }
        await ready.WaitAsync(cancel);
        await one.WaitAsync(cancel);
        try
        {
            IRemoteLink current = Current();
            try
            {
                return await work(current);
            }
            catch (RemoteFailure failed) when (failed.Kind == RemoteFailureKind.Dropped)
            {
                Drop(current, failed);
                throw;
            }
        }
        finally
        {
            one.Release();
        }
    }

    /// <summary>What the session remembers of sudo: whether a password is needed, and the password typed. Wiped when the
    /// session closes; a drop and Reconnect keep it.</summary>
    public SudoState Sudo { get; } = new();

    /// <summary>Runs one operation on the link and the command login together, under the same one-at-a-time lock. The command
    /// login is made on the first call (one login, with the saved secret read again, never retried by itself); a refused one
    /// fails this call and leaves the page connected. A drop of either login is the session's drop, and both close; Reconnect
    /// logs in SFTP alone.</summary>
    /// <exception cref="RemoteFailure">The operation's own, why the command login failed, or why the session is not connected.</exception>
    public async Task<T> RunWithCommandsAsync<T>(Func<IRemoteLink, IRemoteCommands, Task<T>> work, CancellationToken cancel = default)
    {
        Task ready;
        lock (sync)
        {
            ready = Ready;
        }
        await ready.WaitAsync(cancel);
        await one.WaitAsync(cancel);
        try
        {
            IRemoteLink current = Current();
            IRemoteCommands commandsNow = await CommandsAsync(cancel);
            try
            {
                return await work(current, commandsNow);
            }
            catch (RemoteFailure failed) when (failed.Kind == RemoteFailureKind.Dropped)
            {
                Drop(current, failed);
                throw;
            }
        }
        finally
        {
            one.Release();
        }
    }

    /// <summary>Runs one operation that gives nothing.</summary>
    public Task RunAsync(Func<IRemoteLink, Task> work, CancellationToken cancel = default) =>
        RunAsync(async link =>
        {
            await work(link);
            return true;
        }, cancel);

    /// <summary>The names of the server's users and groups, read from its <c>/etc/passwd</c> and <c>/etc/group</c> through the
    /// same channel once a login (no shell, no new login); numbers stay numbers where a file is missing or may not be read.</summary>
    public async Task<UserNames> NamesAsync(CancellationToken cancel = default)
    {
        Task<UserNames> task;
        lock (sync)
        {
            task = names ??= ReadNamesAsync();
        }
        try
        {
            return await task.WaitAsync(cancel);
        }
        catch (RemoteFailure)
        {
            lock (sync)
            {
                if (ReferenceEquals(names, task))
                {
                    names = null;
                }
            }
            throw;
        }
    }

    internal void Start()
    {
        IRemoteLink made;
        CancellationTokenSource cancel = new();
        lock (sync)
        {
            attempt?.Dispose();
            attempt = cancel;
            made = links.Make(Connection);
            link = made;
            State = RemoteState.Connecting;
            Failure = null;
            names = null;
            Ready = Task.Run(() => LoginAsync(made, cancel.Token));
        }
        Changed?.Invoke();
    }

    internal void Close()
    {
        IRemoteLink? last;
        lock (sync)
        {
            closed = true;
            last = link;
            link = null;
            attempt?.Cancel();
        }
        if (last is not null)
        {
            last.Dropped -= OnDropped;
            last.Dispose();
        }
        DropCommands();
        Sudo.Clear();
    }

    private async Task LoginAsync(IRemoteLink made, CancellationToken cancel)
    {
        try
        {
            RemoteLogin login = await loginFor(Connection)
                ?? throw new RemoteFailure(RemoteFailureKind.Refused, "The login was cancelled.");
            await made.ConnectAsync(login with { KeepAlive = keepAlive }, cancel);
            lock (sync)
            {
                if (closed || !ReferenceEquals(link, made))
                {
                    made.Dispose();
                    return;
                }
                made.Dropped += OnDropped;
                Home = made.Home;
                State = RemoteState.Connected;
            }
            Changed?.Invoke();
        }
        catch (RemoteFailure failed)
        {
            Fail(made, failed);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            made.Dispose();
        }
        catch (Exception failed)
        {
            // The edge of a background login: whatever went wrong is the session's state, never an unobserved fault.
            Fail(made, new RemoteFailure(RemoteFailureKind.Failed, failed.Message, failed));
        }
    }

    private async Task<UserNames> ReadNamesAsync()
    {
        string? passwd = await ReadTextAsync("/etc/passwd");
        string? group = await ReadTextAsync("/etc/group");
        return UserNames.Read(passwd, group);
    }

    private async Task<string?> ReadTextAsync(string path)
    {
        try
        {
            byte[] bytes = await RunAsync(link => link.ReadAsync(path, RemoteLimits.LargestFile));
            return System.Text.Encoding.UTF8.GetString(bytes);
        }
        catch (RemoteFailure failed) when (failed.Kind is RemoteFailureKind.NotFound or RemoteFailureKind.Denied or RemoteFailureKind.TooLarge)
        {
            return null;
        }
    }

    /// <summary>The command login, made and logged in on the first call.</summary>
    private async Task<IRemoteCommands> CommandsAsync(CancellationToken cancel)
    {
        lock (sync)
        {
            if (commands is { } existing)
            {
                return existing;
            }
        }
        IRemoteCommands made = links.MakeCommands(Connection);
        try
        {
            RemoteLogin login = await loginFor(Connection)
                ?? throw new RemoteFailure(RemoteFailureKind.Refused, "The login was cancelled.");
            await made.ConnectAsync(login with { KeepAlive = keepAlive }, cancel);
        }
        catch
        {
            made.Dispose();
            throw;
        }
        lock (sync)
        {
            if (closed || State != RemoteState.Connected)
            {
                made.Dispose();
                throw new RemoteFailure(RemoteFailureKind.Dropped, $"Disconnected from {Connection.Address}.");
            }
            made.Dropped += OnCommandsDropped;
            commands = made;
        }
        return made;
    }

    private void OnCommandsDropped(RemoteFailure failed)
    {
        IRemoteLink? gone;
        lock (sync)
        {
            gone = link;
        }
        if (gone is not null)
        {
            Drop(gone, failed);
        }
    }

    /// <summary>Lets go of the command login, if there is one.</summary>
    private void DropCommands()
    {
        IRemoteCommands? last;
        lock (sync)
        {
            last = commands;
            commands = null;
        }
        if (last is not null)
        {
            last.Dropped -= OnCommandsDropped;
            last.Dispose();
        }
    }

    private IRemoteLink Current()
    {
        lock (sync)
        {
            if (State == RemoteState.Connected && link is { } current)
            {
                return current;
            }
            RemoteFailure why = Failure ?? new RemoteFailure(RemoteFailureKind.Dropped, $"Disconnected from {Connection.Address}.");
            throw new RemoteFailure(why.Kind, why.Message, why);
        }
    }

    private void OnDropped(RemoteFailure failed)
    {
        IRemoteLink? gone;
        lock (sync)
        {
            gone = link;
        }
        if (gone is not null)
        {
            Drop(gone, failed);
        }
    }

    private void Drop(IRemoteLink dropped, RemoteFailure why)
    {
        lock (sync)
        {
            if (!ReferenceEquals(link, dropped) || State != RemoteState.Connected)
            {
                return;
            }
            State = RemoteState.Disconnected;
            Failure = why;
        }
        dropped.Dropped -= OnDropped;
        dropped.Dispose();
        DropCommands();
        Changed?.Invoke();
    }

    private void Fail(IRemoteLink failedLink, RemoteFailure why)
    {
        lock (sync)
        {
            if (closed || !ReferenceEquals(link, failedLink))
            {
                failedLink.Dispose();
                return;
            }
            State = RemoteState.Disconnected;
            Failure = why;
        }
        failedLink.Dispose();
        DropCommands();
        Changed?.Invoke();
    }
}
