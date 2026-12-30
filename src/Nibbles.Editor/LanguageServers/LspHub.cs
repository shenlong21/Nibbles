using Nibbles.Core.Files;
using System.ComponentModel;
using Nibbles.Core.Lsp;
using Passenger.Core;

namespace Nibbles.Editor.LanguageServers;

/// <summary>The language servers that are running, one for each kind of server and folder (and one a kind for files with no
/// folder), shared by all the files of that kind that are open. A server starts when the first file of its kind opens, and ends with the window.</summary>
public sealed class LspHub : IDisposable
{
    /// <summary>How long a server may take to answer its introduction: PowerShell's loads modules, and is the slow one.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(90);

    private readonly Dictionary<string, Task<LspSession?>> sessions = new(Paths.Comparer);
    private readonly object gate = new();

    /// <summary>Cancelled when the window closes: it ends the servers still starting, which have no session to end yet.</summary>
    private readonly CancellationTokenSource closing = new();

    /// <summary>What a server asks of the user (a message with answers to choose from) is put here.</summary>
    public Func<string, IReadOnlyList<string>, Task<string?>>? Asked { get; set; }

    /// <summary>A test's stand-in for a server's process: the session it gives is introduced and ended as a real one is.</summary>
    public Func<LspServerKind, LspSession>? StandIn { get; set; }

    public Task<LspSession?> SessionAsync(LspServerKind kind, string? folder)
    {
        // Nothing after the bar is no folder's: a folder is a full path, which is never empty.
        string key = $"{kind.Id}|{folder ?? string.Empty}";
        lock (gate)
        {
            if (!sessions.TryGetValue(key, out Task<LspSession?>? started))
            {
                started = Task.Run(() => StartAsync(kind, folder, key));
                sessions[key] = started;
            }
            return started;
        }
    }

    /// <summary>Lets go of what is remembered of a server, so that the next file starts it afresh (after an install).</summary>
    public void Forget(LspServerKind kind)
    {
        lock (gate)
        {
            foreach (string key in sessions.Keys.Where(key => key.StartsWith(kind.Id + "|", StringComparison.Ordinal)).ToList())
            {
                sessions.Remove(key);
            }
        }
    }

    private async Task<LspSession?> StartAsync(LspServerKind kind, string? folder, string key)
    {
        LspSession? session = null;
        try
        {
            LspLaunch? launch = null;
            if (closing.IsCancellationRequested || (StandIn is null && (launch = kind.Find(folder)) is null))
            {
                Remove(key);
                return null;
            }
            session = StandIn?.Invoke(kind) ?? await LspSession.StartAsync(launch!, folder, closing.Token);
            if (!await session.InitializeAsync(folder, Patience))
            {
                session.Dispose();
                Remove(key);
                return null;
            }
            session.Ended += () => OnEnded(session, key);
            session.MessageAsked = (message, actions) => Asked?.Invoke(message, actions) ?? Task.FromResult<string?>(null);
            return session;
        }
        catch (Exception failed) when (failed is Win32Exception or IOException or InvalidOperationException)
        {
            session?.Dispose();
            Remove(key);
            return null;
        }
    }

    /// <summary>A server that ended is forgotten, so the next file of its kind starts another; one ended by a message that
    /// could not be read is reported as an error nothing expected (the crash log, the status bar).</summary>
    private void OnEnded(LspSession session, string key)
    {
        if (session.Failure is { } failure)
        {
            UnawaitedWork.Observe(Task.FromException(failure));
        }
        Remove(key);
    }

    private void Remove(string key)
    {
        lock (gate)
        {
            sessions.Remove(key);
        }
    }

    public void Dispose()
    {
        List<Task<LspSession?>> running;
        lock (gate)
        {
            running = [.. sessions.Values];
            sessions.Clear();
        }
        foreach (Task<LspSession?> task in running)
        {
            if (task.IsCompletedSuccessfully)
            {
                task.Result?.Dispose();
            }
        }
        closing.Cancel();
    }
}
