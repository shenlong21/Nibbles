using System.Diagnostics;
using System.IO.Pipelines;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App.ServerFiles;
using Nibbles.App.Shell;
using Nibbles.App.SourceControl;
using Nibbles.App.Terminals;
using Nibbles.App.Welcome;
using Nibbles.Core.Files;
using Nibbles.Core.Lsp;
using Nibbles.Core.Remote;
using Nibbles.Core.Scripts;
using Nibbles.Editor.LanguageServers;
using Nibbles.Testing;
using Xunit;
using static Nibbles.Tests.Window.Windows;

namespace Nibbles.Tests.Window;

/// <summary>Several windows of one Nibbles: opened in it, one a folder, brought to the front, and closed without touching
/// each other.</summary>
public sealed class WindowsTests
{
    [Fact]
    public Task New_Window_and_Open_Folder_open_in_this_Nibbles() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = await Rig.Open("a.txt", "a");
        string other = Folder("b.txt");

        await rig.Press(PhysicalKey.N, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => rig.Owner.Windows.Count == 2, "New Window to open one in this Nibbles");
        MainWindow made = Front(rig);
        Assert.Null(OwnFolder(made));
        Assert.True(made.IsVisible);
        Assert.NotEqual(rig.Window.Position, made.Position);
        made.Close();

        OpenFolder(rig.Window, other);
        await Answer(rig.Window, "New Window");

        await Headless.Until(() => rig.Owner.Windows.Count == 2, "the folder's window");
        Assert.Equal(other, OwnFolder(Front(rig)));
        // The window it was asked from stays as it was.
        Assert.Equal(["a.txt"], Names(rig.Window));
        Delete(other);
    });

    [Fact]
    public Task A_start_brings_the_window_last_in_front() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        string other = Folder("b.txt");
        MainWindow second = rig.Another(other);
        second.WindowState = WindowState.Maximized;
        second.WindowState = WindowState.Minimized;

        Assert.True(rig.Owner.Open(null));

        Assert.Same(second, Front(rig));
        Assert.Equal(WindowState.Maximized, second.WindowState);
        // A path that is not there brings it too, and it says so.
        string gone = Path.Combine(other, "nowhere");
        Assert.True(rig.Owner.Open(gone));
        Assert.Contains(gone, second.GetVisualDescendants().OfType<Nibbles.Ui.StatusBar>().Single().Said);
        second.Close();
        rig.Window.Close();
        // With no window left there is nothing to take it: the start becomes the next Nibbles.
        Assert.False(rig.Owner.Open(null));
        Delete(other);
    });

    [Fact]
    public Task A_start_over_a_dialog_brings_the_dialog() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        rig.Window.ShowSettings();
        Avalonia.Controls.Window dialog = await Dialog(rig.Window);
        bool came = false;
        dialog.Activated += (_, _) => came = true;
        File.WriteAllText(rig.PathOf("b.txt"), "b");

        rig.Owner.Open(rig.PathOf("b.txt"));

        await Headless.Until(() => came, "the dialog to come forward");
        // The file opens beneath it.
        Assert.Contains("b.txt", Names(rig.Window));
        dialog.Close();
    });

    [Fact]
    public Task A_folder_open_elsewhere_comes_to_the_front() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        string other = Folder("b.txt");
        string linked = Path.Combine(Folder(), "linked");
        Link(linked, other);
        MainWindow holder = rig.Another(other);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));

        async Task Comes(Action ask, string way)
        {
            rig.Owner.Open(Path.GetDirectoryName(rig.PathOf("a.txt")));
            await Headless.Until(() => Front(rig) == rig.Window, "the first window in front");
            ask();
            await Headless.Until(() => Front(rig) == holder, $"{way} to bring the folder's window");
            // Nothing is asked and nothing opens: this window stays as it is.
            Assert.Empty(rig.Window.OwnedWindows);
            Assert.Equal(2, rig.Owner.Windows.Count);
            Assert.Equal(["a.txt"], Names(rig.Window));
        }

        await Comes(() => OpenFolder(rig.Window, other), "Open Folder");
        await Comes(() => OpenFolder(rig.Window, linked), "Open Folder through a link");
        await Comes(() => OpenFolder(rig.Window, other + Path.DirectorySeparatorChar), "a separator at the end");
        await Comes(() => Recent(rig.Window, other), "Recent Folders");
        await Comes(() => ((ISourceControlHost)rig.Window).OpenFolder(other), "Clone");
        await Comes(() => rig.Owner.Open(linked), "a start");
        // The second check, just before a switch: asked past the first one.
        await Comes(() => Passenger.Core.UnawaitedWork.Observe(((IAppWindow)rig.Window).TakeFolderAsync(other)), "the switch itself");
        // The Welcome page's own list, on a window with no tabs.
        MainWindow welcome = rig.Another();
        rig.Owner.Open(Path.GetDirectoryName(rig.PathOf("a.txt")));
        Button row = welcome.GetVisualDescendants().OfType<WelcomePage>().Single().GetVisualDescendants().OfType<Button>()
            .First(button => button.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == other));
        row.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        await Headless.Until(() => Front(rig) == holder, "the Welcome page to bring the folder's window");
        Assert.Null(OwnFolder(welcome));
        welcome.Close();

        // Its own folder again reloads nothing.
        var tab = Assert.Single(Tabs(rig.Window));
        OpenFolder(rig.Window, Path.GetDirectoryName(rig.PathOf("a.txt"))!);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Same(tab, Assert.Single(Tabs(rig.Window)));

        holder.Close();
        Directory.Delete(linked);
        Delete(other);
    });

    private static void Recent(MainWindow window, string folder)
    {
        MenuItem file = window.BuildMenu().Items.OfType<MenuItem>().First();
        MenuItem recent = file.Items.OfType<MenuItem>().Single(item => Equals(Avalonia.Automation.AutomationProperties.GetName(item), "Recent Folders"));
        recent.Items.OfType<MenuItem>()
            .Single(item => Equals(Avalonia.Automation.AutomationProperties.GetName(item), folder))
            .RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
    }

    [Fact]
    public Task A_file_opens_in_the_innermost_window() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = await Rig.Open("a.txt", "a");
        string outer = Folder("o.txt");
        string inner = Directory.CreateDirectory(Path.Combine(outer, "inner")).FullName;
        File.WriteAllText(Path.Combine(inner, "deep.txt"), "deep");
        File.WriteAllText(Path.Combine(inner, "more.txt"), "more");
        string linked = Path.Combine(Folder(), "linked");
        Link(linked, inner);
        MainWindow wide = rig.Another(outer);
        MainWindow near = rig.Another(inner);

        rig.Owner.Open(Path.Combine(inner, "deep.txt"));
        Assert.Same(near, Front(rig));
        Assert.Contains("deep.txt", Names(near));
        Assert.DoesNotContain("deep.txt", Names(wide));

        // Named through a link, it is the same file, under the window's own name for the folder.
        rig.Owner.Open(Path.Combine(linked, "deep.txt"));
        Assert.Single(Tabs(near), tab => tab.Name == "deep.txt");
        rig.Owner.Open(Path.Combine(linked, "more.txt"));
        Assert.Contains(Tabs(near), tab => Paths.Same(tab.Path, Path.Combine(inner, "more.txt")));

        // Where no window holds it, its folder opens with it.
        string apart = Folder("apart.txt");
        rig.Owner.Open(Path.Combine(apart, "apart.txt"));
        await Headless.Until(() => rig.Owner.Windows.Count == 4, "the file's folder to open");
        Assert.Equal(apart, OwnFolder(Front(rig)));
        Assert.Contains("apart.txt", Names(Front(rig)));
        Front(rig).Close();

        // A Welcome window with nothing open takes it, and no other is made.
        MainWindow blank = rig.Another();
        rig.Owner.Open(Path.Combine(apart, "apart.txt"));
        await Headless.Until(() => OwnFolder(blank) == apart && Names(blank).Contains("apart.txt"), "the blank window to take it");
        Assert.Equal(4, rig.Owner.Windows.Count);

        blank.Close();
        near.Close();
        wide.Close();
        Directory.Delete(linked);
        Delete(outer, apart);
    });

    [Fact]
    public Task Closing_one_ends_its_terminal_and_not_the_others() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        string other = Folder("b.txt");
        MainWindow second = rig.Another(other);
        using Process stays = await Shell(rig.Window);
        using Process goes = await Shell(second);

        Stopwatch taken = Stopwatch.StartNew();
        second.Close();
        taken.Stop();

        // The limit is 3 seconds: a window closing while others stay does not wait for its shells on their thread.
        Assert.True(taken.Elapsed < TimeSpan.FromSeconds(2.5), $"Closing took {taken.Elapsed}: the windows' thread was held.");
        await Headless.Until(() => goes.HasExited, "the closed window's shell to end");
        Assert.False(stays.HasExited);
        Delete(other);
    });

    [Fact]
    public Task Closing_one_ends_its_language_server_and_server_session_and_not_the_others() => Headless.Run(async () =>
    {
        string hosts = Path.Combine(Path.GetTempPath(), $"nibbles-known-{Guid.NewGuid():N}");
        using Rig rig = Rig.Empty();
        File.WriteAllText(rig.PathOf("a.sh"), "echo a\n");
        string other = Folder("b.sh");
        rig.Owner.Trust.Trust(other);
        MainWindow second = rig.Another(other);
        (LspConnection Server, FakeServer Remote) stays = await Served(rig.Window, rig.PathOf("a.sh"), hosts);
        (LspConnection Server, FakeServer Remote) goes = await Served(second, Path.Combine(other, "b.sh"), hosts);

        second.Close();

        await Headless.Until(() => goes.Server.IsClosed && goes.Remote.Ended == 1, "the closed window's servers to end");
        Assert.False(stays.Server.IsClosed, "The other window's language server was ended");
        Assert.Equal(0, stays.Remote.Ended);
        Assert.Equal(LspState.Ready, Tabs(rig.Window).Single(tab => tab.Name == "a.sh").Language!.State);
        rig.Window.Close();
        await Headless.Until(() => stays.Server.IsClosed && stays.Remote.Ended == 1, "the last window's servers to end with it");
        File.Delete(hosts);
        Delete(other);
    });

    /// <summary>A window with a file's language server running (a stand-in, over streams) and a server's page listed (the
    /// fake one): both ends of each, as the server sees them.</summary>
    private static async Task<(LspConnection, FakeServer)> Served(MainWindow window, string file, string hosts)
    {
        LspConnection? server = null;
        window.LanguageServers.Hub.StandIn = _ =>
        {
            Pipe toServer = new();
            Pipe fromServer = new();
            // It answers every request with nothing, which introduces it, and reads what it is told.
            server = new LspConnection(toServer.Reader.AsStream(), fromServer.Writer.AsStream());
            return new LspSession(new LspConnection(fromServer.Reader.AsStream(), toServer.Writer.AsStream()));
        };
        window.OpenFile(file);
        await Headless.Until(() => Tabs(window).Single().Language is { State: LspState.Ready }, "the language server");

        FakeServer remote = new();
        remote.AddFile("/home/user/notes.txt", "one\n");
        ServerFilesController work = window.ServerWork;
        work.Links = remote;
        work.Hosts = new KnownHosts([hosts], []);
        work.TrustAnswer = _ => Task.FromResult(true);
        Connection connection = new(Guid.NewGuid(), "web", "example.test", 22, "user");
        work.Explore(connection);
        ServerPage page = work.Pages.Single(found => found.Connection == connection);
        await Headless.Until(() => page.Entries.Any(), "the server's page to list");
        return (server!, remote);
    }

    private static async Task<Process> Shell(MainWindow window)
    {
        window.TerminalWork.New(OperatingSystem.IsWindows() ? TerminalShells.PowerShell : TerminalShells.GitBash);
        TerminalPanel panel() => window.GetVisualDescendants().OfType<TerminalPanel>().Single();
        await Headless.Until(() => panel().Current is { Session: { IsRunning: true, ProcessId: not null } }, "the shell to start");
        return Process.GetProcessById(panel().Current!.Session.ProcessId!.Value);
    }
}
