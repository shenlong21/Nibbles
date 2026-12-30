using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Nibbles.App.Connections;
using Nibbles.App.Terminals;
using Nibbles.Core.Remote;
using Nibbles.Core.Scripts;
using Nibbles.Core.State;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The server's terminal of the Server Explorer (R10 of the server scripts ledger): opened once a server and found
/// again in the panel or the tab bar, typed into through a hook, an ended one opened afresh in its place, and kept apart
/// from a Connections terminal. No test here starts <c>ssh</c>: the launch is recorded and the typed lines too.</summary>
public sealed class ServerTerminalTests
{
    private static readonly Connection Web = new(Guid.NewGuid(), "web-1", "web.example.com", 22, "deploy");
    private static readonly Connection Db = new(Guid.NewGuid(), "db-1", "db.example.com", 2222, "admin");

    /// <summary>One window whose terminals launch and type into records.</summary>
    private sealed class Setup : IDisposable
    {
        internal const string SshPath = "/usr/bin/ssh";

        private readonly Rig rig;

        public Setup(Rig rig)
        {
            this.rig = rig;
            Terminals.Launching = (title, command, _) =>
            {
                if (command.Program == SshPath)
                {
                    Launches.Add((title, command));
                }
            };
            Terminals.LoginReady = _ => Task.FromResult(true);
            Terminals.Typed = (handle, line) => Typed.Add((handle, line));
            Terminals.Alive = handle => !Ended.Contains(handle);
            rig.Window.ConnectionWork.FindSsh = () => SshPath;
        }

        public List<(string Title, LaunchCommand Command)> Launches { get; } = [];

        public List<(TerminalHandle Handle, string Line)> Typed { get; } = [];

        /// <summary>The terminals counted as logged out.</summary>
        public HashSet<TerminalHandle> Ended { get; } = [];

        public ConnectionsController Connections => rig.Window.ConnectionWork;

        public TerminalsController Terminals => rig.Window.TerminalWork;

        public TerminalPanel Panel => rig.Find<TerminalPanel>()!;

        public void Dispose() => Terminals.Launching = null;
    }

    [Fact]
    public Task The_first_line_opens_the_servers_terminal_logged_in_as_a_connection_and_types_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        using Setup set = new(rig);

        Assert.True(await set.Connections.ToServerTerminal(Web, "cd '/srv/app'"));

        (string title, LaunchCommand command) = Assert.Single(set.Launches);
        Assert.Equal("web-1", title);
        Assert.Equal(Setup.SshPath, command.Program);
        Assert.Equal(Ssh.Arguments(Web), command.Arguments);
        (TerminalHandle handle, string line) = Assert.Single(set.Typed);
        Assert.Equal("cd '/srv/app'", line);
        Assert.Equal(Web.Id, handle.ServerTerminalOf);
        Assert.Same(handle, set.Terminals.ServerTerminal(Web.Id));
        Assert.Contains(handle, set.Panel.Handles);
    });

    [Fact]
    public Task A_later_line_is_typed_into_the_open_terminal_and_brings_it_forward() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        using Setup set = new(rig);
        await set.Connections.ToServerTerminal(Web, "one");
        TerminalHandle server = set.Typed[0].Handle;
        set.Terminals.New(TerminalShells.PowerShell);
        Assert.NotSame(server, set.Panel.Current);

        await set.Connections.ToServerTerminal(Web, "two");

        Assert.Single(set.Launches);
        Assert.Equal(["one", "two"], set.Typed.Select(typed => typed.Line));
        Assert.All(set.Typed, typed => Assert.Same(server, typed.Handle));
        Assert.Same(server, set.Panel.Current);
    });

    [Fact]
    public Task A_terminal_moved_to_the_tab_bar_is_found_and_brought_forward_there() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        using Setup set = new(rig);
        await set.Connections.ToServerTerminal(Web, "one");
        TerminalHandle server = set.Typed[0].Handle;
        TerminalPanel panel = set.Panel;
        await MoveToTabBar(rig, server);
        Assert.DoesNotContain(server, panel.Handles);
        rig.Window.OpenFile(rig.PathOf("a.txt"));
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        await set.Connections.ToServerTerminal(Web, "two");

        Assert.Single(set.Launches);
        Assert.Same(server, set.Terminals.ServerTerminal(Web.Id));
        Assert.Equal(["one", "two"], set.Typed.Select(typed => typed.Line));
        Assert.Equal(server, Assert.IsType<TerminalTab>(rig.Window.Tabs.SelectedItem).Handle);
    });

    [Fact]
    public Task An_ended_terminal_is_opened_afresh_in_its_place() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        using Setup set = new(rig);
        set.Terminals.New(TerminalShells.PowerShell);
        await set.Connections.ToServerTerminal(Web, "one");
        set.Terminals.New(TerminalShells.PowerShell);
        TerminalHandle first = set.Typed[0].Handle;
        List<TerminalHandle> before = [.. set.Panel.Handles];
        int place = before.IndexOf(first);
        set.Ended.Add(first);

        await set.Connections.ToServerTerminal(Web, "again");

        Assert.Equal(2, set.Launches.Count);
        TerminalHandle fresh = set.Typed[1].Handle;
        Assert.NotSame(first, fresh);
        List<TerminalHandle> after = [.. set.Panel.Handles];
        Assert.Equal(before.Count, after.Count);
        Assert.Equal(place, after.IndexOf(fresh));
        Assert.DoesNotContain(first, after);
        Assert.Equal("again", set.Typed[1].Line);
    });

    [Fact]
    public Task Each_server_has_its_own_terminal_and_a_Connections_terminal_is_never_typed_into() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        using Setup set = new(rig);
        set.Connections.Connect(Web);
        await Headless.Until(() => set.Launches.Count == 1, "the Connections terminal to launch");
        TerminalHandle plain = Assert.Single(set.Panel.Handles);
        Assert.Null(plain.ServerTerminalOf);
        Assert.Null(set.Terminals.ServerTerminal(Web.Id));

        await set.Connections.ToServerTerminal(Web, "web line");
        await set.Connections.ToServerTerminal(Db, "db line");
        await set.Connections.ToServerTerminal(Web, "web again");

        Assert.Equal(3, set.Launches.Count);
        Assert.DoesNotContain(set.Typed, typed => typed.Handle == plain);
        TerminalHandle web = set.Terminals.ServerTerminal(Web.Id)!;
        TerminalHandle db = set.Terminals.ServerTerminal(Db.Id)!;
        Assert.NotSame(web, db);
        Assert.Equal(["web line", "web again"], set.Typed.Where(typed => typed.Handle == web).Select(typed => typed.Line));
        Assert.Equal(["db line"], set.Typed.Where(typed => typed.Handle == db).Select(typed => typed.Line));
    });

    [Fact]
    public Task Nothing_types_exit_or_ends_the_terminal() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        using Setup set = new(rig);

        await set.Connections.ToServerTerminal(Web, "cd '/srv'");
        await set.Connections.ToServerTerminal(Web, "./'run.sh'; echo done");
        await set.Connections.ToServerTerminal(Web, "cd '/srv/other'");

        Assert.DoesNotContain(set.Typed, typed => typed.Line.Split(' ', ';', '&').Contains("exit"));
        Assert.Empty(set.Ended);
        Assert.Single(set.Panel.Handles);
        Assert.True(set.Typed[0].Handle.Session.Screen is not null);
    });

    [Fact]
    public Task A_missing_ssh_is_said_and_nothing_is_opened_or_typed() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        using Setup set = new(rig);
        set.Connections.FindSsh = () => null;

        Task<bool> typed = set.Connections.ToServerTerminal(Web, "cd '/srv'");
        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1, "the dialog saying ssh is missing");
        rig.Window.OwnedWindows[0].Close();

        Assert.False(await typed);
        Assert.Empty(set.Launches);
        Assert.Empty(set.Typed);
    });

    [Fact]
    public Task The_connection_dialog_asks_by_default_and_carries_the_choice_through_an_edit() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Connection unasked = Web with { RunsUnasked = true };

        // A new connection asks; ticking it off is kept.
        Task<ConnectionEdit?> made = Show(rig, new ConnectionDialog(null, SecretPlace.Keyring), out ConnectionDialog fresh);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        CheckBox box = Ask(fresh);
        Assert.Equal(true, box.IsChecked);
        Assert.Equal(ConnectionsWords.AskBeforeRunning, box.Content);

        // An edit that leaves it alone keeps what the connection had.
        Task<ConnectionEdit?> kept = Show(rig, new ConnectionDialog(unasked, SecretPlace.Keyring), out ConnectionDialog editing);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Equal(false, Ask(editing).IsChecked);
        editing.GetVisualDescendants().OfType<TextBox>().First(text => text.Text == "web.example.com").Text = "web.example.org";
        Save(editing);
        ConnectionEdit? edit = await kept;
        Assert.True(edit!.Connection.RunsUnasked);
        Assert.Equal("web.example.org", edit.Connection.Host);

        // Ticked again, it asks.
        Task<ConnectionEdit?> again = Show(rig, new ConnectionDialog(unasked, SecretPlace.Keyring), out ConnectionDialog turning);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Ask(turning).IsChecked = true;
        Save(turning);
        Assert.False((await again)!.Connection.RunsUnasked);

        fresh.Close();
        await made;
    });

    [Fact]
    public Task Dont_ask_again_is_kept_with_the_connection_and_read_back_by_a_new_store() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        string folder = Path.GetDirectoryName(rig.PathOf("a.txt"))!;
        ConnectionStore store = new(DataFolder.Of("connections.json"));
        store.Save(folder, Web);

        await rig.Window.ConnectionWork.KeepRunsUnasked(Web);

        Assert.True(rig.Window.ConnectionWork.Current(Web.Id)!.RunsUnasked);
        Assert.True(new ConnectionStore(DataFolder.Of("connections.json")).For(folder).Single(saved => saved.Id == Web.Id).RunsUnasked);
        Assert.Null(rig.Window.ConnectionWork.Current(Guid.NewGuid()));
    });

    private static Task<ConnectionEdit?> Show(Rig rig, ConnectionDialog dialog, out ConnectionDialog shown)
    {
        shown = dialog;
        return dialog.ShowDialog<ConnectionEdit?>(rig.Window);
    }

    private static CheckBox Ask(ConnectionDialog dialog) =>
        dialog.GetVisualDescendants().OfType<CheckBox>().Single(box => Equals(box.Content, ConnectionsWords.AskBeforeRunning));

    private static void Save(ConnectionDialog dialog)
    {
        // A password is asked for where none is saved.
        dialog.GetVisualDescendants().OfType<TextBox>().Single(text => text.PasswordChar != default).Text = "secret";
        Button save = dialog.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Save"));
        save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    /// <summary>Moves a terminal to the editor's tab bar as dropping its tab on the editor area does (the window's own move,
    /// which no control reaches while the panel is not laid out headless).</summary>
    private static async Task MoveToTabBar(Rig rig, TerminalHandle handle)
    {
        typeof(Nibbles.App.Shell.MainWindow).GetMethod("MoveToEditor", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(rig.Window, [handle]);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
    }
}
