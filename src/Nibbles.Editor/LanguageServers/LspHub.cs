using Nibbles.Core.Files;
using System.ComponentModel;
using Nibbles.Core.Lsp;
using Nibbles.Core.Trust;
using Passenger.Core;

namespace Nibbles.Editor.LanguageServers;

/// <summary>What a file got when it asked for its server.</summary>
/// <param name="Session">The running server; null where the file has none.</param>
/// <param name="State">Ready with a session, else why there is none.</param>
/// <param name="Lost">Cancelled when the server is ended because trust it stood on went.</param>
public sealed record LspJoin(LspSession? Session, LspState State, CancellationToken Lost = default);

/// <summary>The language servers that are running, one for each kind of server and folder (and one a kind for files with no
/// folder), shared by all the files of that kind that are open. A server starts when the first file of its kind opens, and ends with the window.
/// A file gets one only where its own folder and the window's are trusted, and the server ends when any trust it stands on
/// does.</summary>
public sealed class LspHub : IDisposable
{
    /// <summary>How long a server may take to answer its introduction: PowerShell's loads modules, and is the slow one.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(90);

    private readonly TrustedFolders trust;
    private readonly Dictionary<string, Server> servers = new(Paths.Comparer);
    private readonly object gate = new();

    /// <summary>Cancelled when the window closes: it ends the servers still starting, which have no session to end yet.</summary>
    private readonly CancellationTokenSource closing = new();

    /// <param name="trust">Which folders a server may be started for.</param>
    public LspHub(TrustedFolders trust) => this.trust = trust;

    /// <summary>What a server asks of the user (a message with answers to choose from) is put here.</summary>
    public Func<string, IReadOnlyList<string>, Task<string?>>? Asked { get; set; }

    /// <summary>A test's stand-in for a server's process: the session it gives is introduced and ended as a real one is.</summary>
    public Func<LspServerKind, LspSession>? StandIn { get; set; }

    /// <summary>The server for a file, started if none of its kind runs for the folder. The disk is read off the caller's
    /// thread.</summary>
    /// <param name="kind">Which server.</param>
    /// <param name="folder">The window's folder, or null with none.</param>
    /// <param name="file">The file that asks.</param>
    public Task<LspJoin> SessionAsync(LspServerKind kind, string? folder, string file) => Task.Run(() => JoinAsync(kind, folder, file));

    /// <summary>Lets go of what is remembered of a server, so that the next file starts it afresh (after an install).</summary>
    public void Forget(LspServerKind kind)
    {
        lock (gate)
        {
            foreach (string key in servers.Keys.Where(key => key.StartsWith(kind.Id + "|", StringComparison.Ordinal)).ToList())
            {
                servers.Remove(key);
            }
        }
    }

    private async Task<LspJoin> JoinAsync(LspServerKind kind, string? folder, string file)
    {
        // Nothing after the bar is no folder's: a folder is a full path, which is never empty.
        string key = $"{kind.Id}|{folder ?? string.Empty}";
        LspLaunch? launch = null;
        List<TrustGrant>? grants;
        try
        {
            // What is not installed is said to be missing, trusted or not: there is nothing to trust a folder for.
            if (StandIn is null && (launch = kind.Find(folder)) is null)
            {
                return new LspJoin(null, LspState.Missing);
            }
            grants = Grants(folder, file);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            return new LspJoin(null, LspState.Failed);
        }
        if (grants is null)
        {
            return new LspJoin(null, LspState.Untrusted);
        }
        Server? server;
        lock (gate)
        {
            if (closing.IsCancellationRequested)
            {
                return new LspJoin(null, LspState.Failed);
            }
            if (!servers.TryGetValue(key, out server))
            {
                Server made = new(closing.Token);
                made.Started = new Lazy<Task<LspSession?>>(() => Task.Run(() => StartAsync(kind, folder, launch, grants[0], key, made)));
                servers[key] = server = made;
            }
        }
        // Each file's trust is watched before it joins; one already gone ends the server here.
        foreach (TrustGrant grant in grants)
        {
            server.Watch(grant, () => Revoke(key, server));
        }
        LspSession? session = server.IsLost ? null : await server.Started.Value;
        return server.IsLost ? new LspJoin(null, LspState.Untrusted)
            : session is null ? new LspJoin(null, LspState.Failed)
            : new LspJoin(session, LspState.Ready, server.Lost);
    }

    /// <summary>The folders a file's server needs trust for: the window's, where it has one, and the folder the file is in, by
    /// the name it has and by where it leads. Follows links on the disk, so it is not for the window's thread.</summary>
    public static IReadOnlyList<string> NeededFor(string? folder, string file) =>
        [.. new[] { folder, Path.GetDirectoryName(Path.GetFullPath(file)), Path.GetDirectoryName(Paths.Real(file)) }
            .OfType<string>().Distinct(Paths.Comparer)];

    /// <summary>A grant for the window's folder, where it has one, and for the folder the file is in, by the name it has and
    /// by where it leads; null where any of them is not trusted.</summary>
    private List<TrustGrant>? Grants(string? folder, string file)
    {
        List<TrustGrant> grants = [];
        foreach (string at in NeededFor(folder, file))
        {
            if (trust.Look(at).Grant is not { } grant)
            {
                return null;
            }
            grants.Add(grant);
        }
        return grants;
    }

    /// <summary>Trust a server stood on has gone: it is ended, and forgotten. Runs on whatever thread took the trust
    /// away.</summary>
    private void Revoke(string key, Server server)
    {
        Remove(key, server);
        server.Revoke();
    }

    private async Task<LspSession?> StartAsync(
        LspServerKind kind, string? folder, LspLaunch? launch, TrustGrant grant, string key, Server server)
    {
        LspSession? session = null;
        try
        {
            session = StandIn?.Invoke(kind) ?? await LspSession.StartAsync(launch!, folder, grant, server.Ends);
            server.Hold(session);
            if (!await session.InitializeAsync(folder, Patience) || server.IsLost)
            {
                Discard();
                return null;
            }
            session.Ended += () => OnEnded(session, key, server);
            session.MessageAsked = (message, actions) => Asked?.Invoke(message, actions) ?? Task.FromResult<string?>(null);
            return session;
        }
        catch (Exception failed) when (failed is Win32Exception or IOException or InvalidOperationException or OperationCanceledException)
        {
            Discard();
            return null;
        }

        void Discard()
        {
            // One that may no longer run is given no goodbye.
            if (server.IsLost)
            {
                session?.End();
            }
            else
            {
                session?.Dispose();
            }
            Remove(key, server);
            server.LetGo();
        }
    }

    /// <summary>A server that ended is forgotten, so the next file of its kind starts another; one ended by a message that
    /// could not be read is reported as an error nothing expected (the crash log, the status bar).</summary>
    private void OnEnded(LspSession session, string key, Server server)
    {
        if (!server.IsLost && session.Failure is { } failure)
        {
            UnawaitedWork.Observe(Task.FromException(failure));
        }
        Remove(key, server);
        server.LetGo();
    }

    private void Remove(string key, Server server)
    {
        lock (gate)
        {
            if (servers.TryGetValue(key, out Server? held) && held == server)
            {
                servers.Remove(key);
            }
        }
    }

    public void Dispose()
    {
        List<Server> running;
        lock (gate)
        {
            running = [.. servers.Values];
            servers.Clear();
        }
        foreach (Server server in running)
        {
            server.LetGo();
            if (server.Started is { IsValueCreated: true, Value.IsCompletedSuccessfully: true })
            {
                server.Started.Value.Result?.Dispose();
            }
        }
        closing.Cancel();
    }

    /// <summary>One server, from before it starts: the trust it stands on, and what ends it.</summary>
    private sealed class Server
    {
        private readonly CancellationTokenSource lost = new();
        private readonly CancellationTokenSource ends;
        private readonly Dictionary<TrustGrant, CancellationTokenRegistration> watched = [];
        private LspSession? session;
        private bool letGo;

        public Server(CancellationToken closing) => ends = CancellationTokenSource.CreateLinkedTokenSource(closing, lost.Token);

        public Lazy<Task<LspSession?>> Started { get; set; } = null!;

        /// <summary>Cancelled when trust it stood on went.</summary>
        public CancellationToken Lost => lost.Token;

        public bool IsLost => lost.IsCancellationRequested;

        /// <summary>Cancelled with <see cref="Lost"/>, or as the window closes.</summary>
        public CancellationToken Ends => ends.Token;

        public void Watch(TrustGrant grant, Action gone)
        {
            lock (watched)
            {
                if (!letGo && !watched.ContainsKey(grant))
                {
                    // One already ended runs it here and now.
                    watched[grant] = grant.Ended.Register(gone);
                }
            }
        }

        public void Hold(LspSession started)
        {
            lock (watched)
            {
                session = started;
            }
            if (IsLost)
            {
                started.End();
            }
        }

        public void Revoke()
        {
            lost.Cancel();
            LspSession? running;
            lock (watched)
            {
                running = session;
            }
            running?.End();
            LetGo();
        }

        /// <summary>The grants outlive the server: nothing of it may stay hooked to them.</summary>
        public void LetGo()
        {
            lock (watched)
            {
                letGo = true;
                foreach (CancellationTokenRegistration registration in watched.Values)
                {
                    registration.Unregister();
                }
                watched.Clear();
            }
        }
    }
}
