using Nibbles.Core.Remote;
using Nibbles.Editor;

namespace Nibbles.App.ServerFiles;

/// <summary>
/// What the page does about running a script on the server, short of running it: the run bits (Make Executable and Remove
/// Executable, one row or many), what a run asks first (a fresh stat, the login's ids, a save), and the events the page
/// raises for the terminal, Run and Set Arguments…, which the one that runs scripts answers. Each file is read fresh and set
/// one step at a time on the session's own login, so the page lists and a save runs between them, and a refusal does not stop
/// the rest. Nothing here is run.
/// </summary>
internal sealed partial class ServerFilesController
{
    /// <summary>The page's Terminal was asked for: the connection, and the folder the page shows.</summary>
    public event Action<Connection, string>? TerminalRequested;

    /// <summary>A script of a page was asked to run: the connection, the row, and whether its run bit is to be added first.</summary>
    public event Action<Connection, RemoteEntry, bool>? RunRequested;

    /// <summary>Set Arguments… was asked on a row of a page: the connection and the row.</summary>
    public event Action<Connection, RemoteEntry>? ArgumentsRequested;

    /// <summary>A file or folder was renamed or moved on a server: the connection's id, where it was and where it is, and a
    /// question for a path that was under where it was: whether that one went with it (a folder moved only in part leaves
    /// some behind). Whatever is kept by path (the arguments of a script) follows what went.</summary>
    public event Action<Guid, string, string, Func<string, Task<bool>>>? Moved;

    private void WireModes(PageState state)
    {
        ServerPage page = state.Page;
        page.TerminalRequested += () => TerminalRequested?.Invoke(page.Connection, page.Folder);
        page.RunRequested += (entry, make) => RunRequested?.Invoke(page.Connection, entry, make);
        page.ArgumentsRequested += entry => ArgumentsRequested?.Invoke(page.Connection, entry);
        page.ModeRequested += (entries, add) => Observe(ChangeModeAsync(state, entries, add));
    }

    // ---- the run bits ----

    /// <summary>Adds (<paramref name="add"/>) or takes away the run bits of the files, each read fresh and set in turn on the
    /// page's session. A file that would not change is passed over, a refusal goes on to the rest, and the status bar says what
    /// was done and the server's words for the first refusal. The page lists again, keeping the rows chosen, so its permissions
    /// column shows the change at once.</summary>
    private async Task ChangeModeAsync(PageState state, IReadOnlyList<RemoteEntry> entries, bool add)
    {
        string where = state.Page.Folder;
        RemoteSession session = state.Hold.Session;
        string? first = null;
        string? failedName = null;
        string? why = null;
        int wanted = 0;
        int done = 0;
        foreach (RemoteEntry entry in entries.Where(entry => entry.Kind == RemoteKind.File))
        {
            try
            {
                RemoteEntry now = await session.RunAsync(link => link.StatAsync(entry.FullPath, follow: false));
                int mode = add ? RemoteRun.WithRun(now.Mode) : RemoteRun.WithoutRun(now.Mode);
                if (now.Kind != RemoteKind.File || mode == now.Mode)
                {
                    continue;
                }
                wanted++;
                first ??= entry.Name;
                await session.RunAsync(link => link.SetModeAsync(entry.FullPath, mode));
                done++;
            }
            catch (RemoteFailure failed)
            {
                failedName ??= entry.Name;
                why ??= failed.Message;
            }
        }
        // A file that could not even be read counts as one wanted, so that "0 of 1" and "Made 3 of 4" are true.
        wanted = Math.Max(wanted, done + (failedName is null ? 0 : 1));
        host.Say(wanted == 0 ? ServerFilesWords.NothingToChange(add) : ServerFilesWords.ModeChanged(add, first ?? failedName ?? string.Empty, done, wanted, failedName, why));
        await RelistAsync(state, where, state.Page.ChosenNames);
    }

    /// <summary>Adds the run bits of one file on a server, as Make Executable and Run needs first: read fresh, set, and read
    /// again. Where the server refuses, the status bar says its words and nothing is returned. Where the page of the server
    /// shows the file's folder it lists again, so its column shows the change.</summary>
    /// <returns>The file as it is now (whether or not this login may run it, which <see cref="RemoteRun.MayRun"/> says), or null
    /// where it could not be changed.</returns>
    public async Task<RemoteEntry?> MakeExecutableAsync(Connection connection, string path)
    {
        string name = RemotePath.Name(path);
        if (SessionOf(connection) is not { } session)
        {
            return null;
        }
        try
        {
            RemoteEntry now = await session.RunAsync(link => link.StatAsync(path, follow: true));
            int mode = RemoteRun.WithRun(now.Mode);
            if (mode != now.Mode)
            {
                await session.RunAsync(link => link.SetModeAsync(path, mode));
                now = await session.RunAsync(link => link.StatAsync(path, follow: true));
            }
            if (pages.TryGetValue(connection.Id, out PageState? state) && state.Page.Folder == RemotePath.Parent(path))
            {
                await RelistAsync(state, state.Page.Folder, state.Page.ChosenNames);
            }
            return now;
        }
        catch (RemoteFailure failed)
        {
            host.Say(ServerFilesWords.CouldNotMakeExecutable(name, failed.Message));
            return null;
        }
    }

    // ---- what a run asks first ----

    /// <summary>The numbers this connection's login runs as, read from the server's <c>passwd</c> and <c>group</c> (the page
    /// reads them already: no command), or null where they do not list it, as a directory service's user.</summary>
    public async Task<LoginIds?> LoginOf(Connection connection) =>
        SessionOf(connection, say: false) is { } session ? (await NamesAsync(session)).Login(connection.User) : null;

    /// <summary>A remote file's entry as the server has it now, for a run to ask whether this login may run it. Null, with the
    /// status bar saying why, where the tab is no remote file's, the file is deleted, or the server cannot be asked.</summary>
    public async Task<RemoteEntry?> StatForRunAsync(EditorTab tab)
    {
        if (!files.TryGetValue(tab, out FileState? file))
        {
            return null;
        }
        if (file.Gone)
        {
            host.Say(ServerFilesWords.RunGone(tab.Name));
            return null;
        }
        return await StatForRunAsync(file.Connection, file.Path);
    }

    /// <summary>A file's entry as the server has it now, read on the connection's page session: what a run from a page's row
    /// goes by, not what the listing showed (the mode may have changed since). Null, with the status bar saying why, where the
    /// file is gone or the server cannot be asked.</summary>
    public async Task<RemoteEntry?> StatForRunAsync(Connection connection, string path)
    {
        if (SessionOf(connection) is not { } session)
        {
            return null;
        }
        try
        {
            return await session.RunAsync(link => link.StatAsync(path, follow: true));
        }
        catch (RemoteFailure failed)
        {
            host.Say(failed.Kind == RemoteFailureKind.NotFound ? ServerFilesWords.RunGone(RemotePath.Name(path)) : failed.Message);
            return null;
        }
    }

    /// <summary>Saves a remote file before it runs: true only where it is clean afterwards and not gone. A file being saved is
    /// refused (never waited on blindly), and one whose save was refused or that still holds edits does not run the old file;
    /// the status bar says why.</summary>
    public async Task<bool> SaveForRunAsync(EditorTab tab)
    {
        if (!files.TryGetValue(tab, out FileState? file))
        {
            return false;
        }
        if (file.Gone)
        {
            host.Say(ServerFilesWords.RunGone(tab.Name));
            return false;
        }
        if (file.Saving)
        {
            host.Say(ServerFilesWords.RunWhileSaving(tab.Name));
            return false;
        }
        if (tab.Dirty)
        {
            await SaveAsync(tab);
        }
        if (tab.Dirty || file.Gone)
        {
            host.Say(ServerFilesWords.RunNotSaved(tab.Name));
            return false;
        }
        return true;
    }

    /// <summary>The session of a connection where it is up; else says it is not (unless <paramref name="say"/> is false) and
    /// gives null.</summary>
    private RemoteSession? SessionOf(Connection connection, bool say = true)
    {
        if (sessions?.Find(connection.Id) is { State: RemoteState.Connected } session)
        {
            return session;
        }
        if (say)
        {
            host.Say(ServerFilesWords.Disconnected(connection.Address));
        }
        return null;
    }
}
