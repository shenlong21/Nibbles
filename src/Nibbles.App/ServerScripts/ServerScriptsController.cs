using Avalonia.Controls;
using Nibbles.App.Connections;
using Nibbles.App.ScriptArguments;
using Nibbles.App.ServerFiles;
using Nibbles.Core.Files;
using Nibbles.Core.Remote;
using Nibbles.Core.Scripts;
using Nibbles.Editor;
using Passenger.Core;

namespace Nibbles.App.ServerScripts;

/// <summary>What the run asks the person before it types: the file, the line to be typed, whether its run bit is added first,
/// and whether the question may be turned off for the server.</summary>
internal sealed record RunAsk(Connection Connection, string Name, string Line, bool MakesExecutable, bool CanTurnOff);

/// <summary>The person's answer to a <see cref="RunAsk"/>: whether to go on, and whether to stop asking for this server.</summary>
internal readonly record struct RunReply(bool Go, bool NeverAgain);

/// <summary>
/// Running a script on a server: the one order every run goes through (save, read the mode, ask, make executable, type the
/// line into the server's terminal). It joins the page (<see cref="ServerFilesController"/>, which only raises what was asked
/// and reads the server), the logins (<see cref="ConnectionsController"/>, which types into the terminal), the scripts'
/// arguments (<see cref="ScriptArgumentsController"/>) and the window; it never touches the page's controls or a terminal
/// itself.
/// </summary>
internal sealed class ServerScriptsController
{
    private readonly IServerScriptsHost host;
    private readonly ServerFilesController files;
    private readonly ConnectionsController connections;

    private readonly ScriptArgumentsController arguments;

    public ServerScriptsController(IServerScriptsHost host, ServerFilesController files, ConnectionsController connections,
        ScriptArgumentsController arguments)
    {
        this.arguments = arguments;
        this.host = host;
        this.files = files;
        this.connections = connections;
        files.TerminalRequested += Terminal;
        files.RunRequested += (connection, entry, _) => Observe(RunEntryAsync(connection, entry));
        files.ArgumentsRequested += (connection, entry) => Observe(arguments.AskAsync(Target(connection.Id, entry.FullPath)));
        files.Moved += (connection, from, to, went) => Observe(FollowedAsync(connection, from, to, went));
    }

    /// <summary>A test's hook: answers the question before a run (what it asked, and Run or Cancel with the box) in place of
    /// the dialog.</summary>
    internal Func<RunAsk, Task<RunReply>>? RunAnswer { get; set; }

    // ---- what a tab is ----

    /// <summary>Whether the tab is a file on a server that runs there: a shell script, by what <see cref="Languages"/> says.</summary>
    public bool IsScript(EditorTab? tab) =>
        tab is { IsRemote: true } && Languages.Of(tab.Name)?.RunsOnServer == true && files.ConnectionOf(tab) is not null;

    /// <summary>The script a tab of a server's file is, for its arguments; null where it is none.</summary>
    public ScriptTarget? TargetOf(EditorTab tab) =>
        IsScript(tab) && files.ConnectionOf(tab) is { } connection && files.RemotePathOf(tab) is { } path
            ? Target(connection.Id, path) : null;

    /// <summary>A server's script is read by the shell there, which is bash's rules.</summary>
    private static ScriptTarget Target(Guid connection, string path) =>
        new(ScriptKey.OnServer(connection, path), RemotePath.Name(path), ShellType.GitBash);

    // ---- the terminal ----

    /// <summary>The page's Terminal: the server's terminal, in the folder the page shows.</summary>
    public void Terminal(Connection connection, string folder) =>
        Observe(connections.ToServerTerminal(connection, RemoteRun.CdLine(folder)));

    // ---- running ----

    /// <summary>Runs a script a page's row names (its Run, or Make Executable and Run). Its mode is read fresh, not taken from
    /// the listing: whether the run bit is added first is decided by what the server has now.</summary>
    public async Task RunEntryAsync(Connection connection, RemoteEntry entry)
    {
        if (await files.StatForRunAsync(connection, entry.FullPath) is { } now)
        {
            await RunAsync(connection, entry.FullPath, now);
        }
    }

    /// <summary>Runs the remote script of an open tab (F5, the editor's Run): saved first, its mode read fresh. Nothing runs
    /// where the file is not saved, is being saved or was deleted, and the status bar says why.</summary>
    public async Task RunTabAsync(EditorTab tab)
    {
        if (!IsScript(tab) || files.ConnectionOf(tab) is not { } connection || files.RemotePathOf(tab) is not { } path)
        {
            return;
        }
        if (!await files.SaveForRunAsync(tab) || await files.StatForRunAsync(tab) is not { } now)
        {
            return;
        }
        await RunAsync(connection, path, now);
    }

    /// <summary>The order every run goes through, after the file was saved (for a tab) and its mode read: the question, the
    /// run bit where it is asked for, then the line typed into the server's terminal.</summary>
    private async Task RunAsync(Connection listed, string path, RemoteEntry entry)
    {
        string name = RemotePath.Name(path);
        string folder = RemotePath.Parent(path);
        if ((RemoteRun.CheckWord(folder) ?? RemoteRun.CheckWord(name)) is not null)
        {
            host.Say(ServerScriptsWords.NameHoldsLineBreak(name));
            return;
        }
        // What was kept (Don't ask again) may be newer than the connection the page holds.
        Connection connection = connections.Current(listed.Id) ?? listed;
        LoginIds? login = await files.LoginOf(connection);
        bool make = !RemoteRun.MayRun(entry, login);
        string typed = arguments.Of(ScriptKey.OnServer(connection.Id, path)) ?? string.Empty;
        if (RemoteRun.CheckArguments(typed) is { } refused)
        {
            host.Say(refused);
            return;
        }
        string line = RemoteRun.Line(folder, name, typed);

        if (!connection.RunsUnasked || make)
        {
            RunReply reply = await AskAsync(new RunAsk(connection, name, line, make, !connection.RunsUnasked), entry);
            if (!reply.Go)
            {
                return;
            }
            if (reply.NeverAgain)
            {
                await connections.KeepRunsUnasked(connection);
            }
        }
        if (make)
        {
            if (await files.MakeExecutableAsync(connection, path) is not { } now)
            {
                return;
            }
            if (!RemoteRun.MayRun(now, login))
            {
                host.Say(ServerScriptsWords.StillCannot(name, connection.User, RemoteListing.Permissions(now)[1..]));
                return;
            }
        }
        await connections.ToServerTerminal(connection, line);
    }

    /// <summary>Asks before a run: where the server asks every time, naming it and the line typed; where it does not, only
    /// when the run bit is to be added.</summary>
    private async Task<RunReply> AskAsync(RunAsk ask, RemoteEntry entry)
    {
        if (RunAnswer is { } answer)
        {
            return await answer(ask);
        }
        string after = RemoteListing.Permissions(entry with { Mode = RemoteRun.WithRun(entry.Mode) })[1..];
        string before = RemoteListing.Permissions(entry)[1..];
        string address = ask.Connection.Address;
        string message = ask.CanTurnOff
            ? ServerScriptsWords.Nudge(ask.Name, ask.Connection.Name, address, ask.Line) + (ask.MakesExecutable ? "\n\n" + ServerScriptsWords.BitAdded(before, after) : string.Empty)
            : ServerScriptsWords.NotExecutable(ask.Name, ask.Connection.User, before, after);
        CheckBox? never = ask.CanTurnOff ? Dialogs.NeverAgain(ServerScriptsWords.DontAskAgain) : null;
        bool go = await Dialogs.ConfirmAsync(host.Owner, ask.CanTurnOff ? ServerScriptsWords.NudgeTitle : ServerScriptsWords.MakeTitle, message,
            ask.MakesExecutable ? ServerFilesWords.MakeExecutableAndRun : ServerFilesWords.Run, never: never);
        return new RunReply(go, go && never?.IsChecked == true);
    }

    // ---- arguments ----

    /// <summary>The script a file or folder held was renamed or moved on the page: the arguments follow it.</summary>
    private async Task FollowedAsync(Guid connection, string from, string to, Func<string, Task<bool>> went)
    {
        foreach (ScriptKey key in arguments.KeysOf(connection).Where(key => RemotePath.Within(key.Path, from)))
        {
            if (await went(key.Path))
            {
                arguments.Move(key, ScriptKey.OnServer(connection, RemotePath.Rebase(key.Path, from, to)));
            }
        }
    }

    private static void Observe(Task work) => UnawaitedWork.Observe(work);
}
