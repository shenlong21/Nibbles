using System.Security.AccessControl;
using System.Security.Principal;
using System.IO.Pipelines;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Nibbles.App.Docking;
using Nibbles.App.ServerFiles;
using Nibbles.App.Shell;
using Nibbles.App.Terminals;
using Nibbles.App.Welcome;
using Nibbles.Core.Files;
using Nibbles.Core.Lsp;
using Nibbles.Core.Remote;
using Nibbles.Core.Scripts;
using Nibbles.Core.State;
using Nibbles.Editor;
using Nibbles.Editor.LanguageServers;
using Nibbles.Terminal;
using Nibbles.Testing;
using Nibbles.Ui;
using Passenger.Editor;
using Xunit;
using static Nibbles.Tests.Window.Windows;

namespace Nibbles.Tests.Window;

/// <summary>A window with no folder open (<c>docs/features/2026-12-30-no-folder.md</c>, R2 to R6): what it says and greys,
/// what works in it as ever, and what stays when it is given its first folder.</summary>
public sealed class NoFolderTests
{
    private const string Marker = "marker-of-the-home-folder.txt";

    /// <summary>The commands that work on the open folder.</summary>
    private static readonly string[] NeedAFolder =
    [
        "Go to File…", "Recent Files", "Find in Files", "Replace in Files", "New File…", "Compare Files…", "File History",
        "Branches…", "Commit…", "Commit and Push…", "Fetch", "Pull", "Push", "Stash All Changes", "Pop Latest Stash",
        "Discard Change at Caret", "New Branch…",
    ];

    [Fact]
    public Task Nothing_in_the_window_names_or_watches_the_home_folder() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        File.WriteAllText(Path.Combine(rig.Home, Marker), "x");
        MainWindow window = rig.Another();
        await Headless.Pass(TimeSpan.FromMilliseconds(300));

        Assert.Equal("Nibbles", window.Title);
        Assert.Null(OwnFolder(window));
        Assert.Null(Watcher(window));
        foreach (string id in new[] { ToolWindowIds.Explorer, ToolWindowIds.Git, ToolWindowIds.Connections, ToolWindowIds.Find })
        {
            window.Tools.Show(id);
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            Assert.All(Shown(window), text =>
            {
                Assert.DoesNotContain(rig.Home, text, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain(Path.GetFileName(rig.Home), text, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain(Marker, text, StringComparison.OrdinalIgnoreCase);
            });
        }
        window.Tools.Show(ToolWindowIds.Explorer);
        await Pictures(window, "no-folder");
    });

    [Theory]
    [InlineData(ToolWindowIds.Explorer, "no-folder-explorer")]
    [InlineData(ToolWindowIds.Find, "no-folder-find")]
    [InlineData(ToolWindowIds.Git, "no-folder-git")]
    public Task A_panel_of_a_folder_says_none_is_open_and_its_button_opens_one(string panel, string picture) => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        MainWindow window = rig.Another();
        string folder = Folder("a.txt");
        window.Tools.Show(panel);
        await Headless.Until(() => OfferedButton(window) is { Bounds.Height: > 0 }, "the panel's button");
        Assert.Contains(NoFolderWords.Said, Shown(window));
        await Pictures(window, picture);

        window.FolderPicker = () => Task.FromResult<string?>(folder);
        Press(window, OfferedButton(window)!);

        await Headless.Until(() => OwnFolder(window) is { } own && Paths.Same(own, folder), "the folder to open");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.DoesNotContain(NoFolderWords.Said, Shown(window));
        window.Close();
        Delete(folder);
    });

    [Fact]
    public Task What_needs_a_folder_is_greyed_and_says_why() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        MainWindow window = rig.Another();
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        foreach (string name in NeedAFolder)
        {
            AppAction command = window.Commands.Single(action => action.Name == name);
            Assert.False(command.Can(), $"{name} can run with no folder");
            Assert.Equal(NoFolderWords.Why, command.Why);
            command.Run();
        }
        Assert.Empty(window.OwnedWindows);
        Assert.True(window.GetVisualDescendants().OfType<WelcomePage>().Single().NoFolder);
        StatusBar status = window.GetVisualDescendants().OfType<StatusBar>().Single();
        foreach ((PhysicalKey key, RawInputModifiers held) in new[]
        {
            (PhysicalKey.P, RawInputModifiers.Control),
            (PhysicalKey.E, RawInputModifiers.Control),
            (PhysicalKey.F, RawInputModifiers.Control | RawInputModifiers.Shift),
            (PhysicalKey.H, RawInputModifiers.Control | RawInputModifiers.Shift),
            (PhysicalKey.Z, RawInputModifiers.Control | RawInputModifiers.Alt),
        })
        {
            status.Said = null;
            window.KeyPressQwerty(key, held);
            window.KeyReleaseQwerty(key, held);
            await Headless.Pass(TimeSpan.FromMilliseconds(50));
            Assert.Contains(NoFolderWords.Why, status.Said);
        }
        // What is not of a folder is as ever.
        Assert.True(window.Commands.Single(action => action.Name == "Clone Repository…").Can());
        Assert.True(window.Commands.Single(action => action.Name == "Open Folder…").Can());
    });

    [Fact]
    public Task A_file_an_untitled_one_a_server_and_Settings_work_as_ever() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        MainWindow window = rig.Another();
        string outside = Folder("a.sh");
        string hosts = Path.GetTempFileName();
        string file = Path.Combine(outside, "a.sh");
        rig.Owner.Trust.Trust(outside);

        // Its language server has no root to take, and serves all the same.
        await Served(window, file, hosts);
        EditorTab tab = Tabs(window).Single();
        Assert.Equal(LspState.Ready, tab.Language!.State);
        window.OpenFile(file);
        await Write(window, tab, "typed ");
        Run(window, "Save");
        Assert.Equal("typed a.sh", File.ReadAllText(file));

        Run(window, "New Untitled File");
        await Headless.Until(() => Tabs(window).Any(other => other.IsUntitled), "an untitled file");
        EditorTab untitled = Tabs(window).Single(other => other.IsUntitled);
        await Write(window, untitled, "kept");
        string saved = Path.Combine(outside, "saved.txt");
        window.SavePicker = _ => Task.FromResult<string?>(saved);
        Run(window, "Save");
        await Headless.Until(() => File.Exists(saved), "the untitled file to be saved");
        Assert.Equal("kept", File.ReadAllText(saved));

        Assert.Single(window.ServerWork.Pages);
        Run(window, "Settings…");
        Avalonia.Controls.Window settings = await Dialog(window);
        settings.Close();
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        window.Close();
        File.Delete(hosts);
        Delete(outside);
    });

    [Theory]
    [InlineData("button")]
    [InlineData("menu")]
    [InlineData("recent")]
    [InlineData("handed over")]
    public Task A_folder_fills_the_same_window_and_what_was_open_stays(string way) => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        string folder = Folder("kept.txt", "mine.txt");
        string outside = Folder("out.sh");
        string hosts = Path.GetTempFileName();
        rig.Owner.Trust.Trust(folder);
        rig.Owner.Trust.Trust(outside);
        // The folder was left with a tab and an untitled text of its own, numbered as the window's first will be.
        MainWindow before = rig.Another(folder);
        before.OpenFile(Path.Combine(folder, "kept.txt"));
        Run(before, "New Untitled File");
        await Headless.Until(() => Tabs(before).Any(tab => tab.IsUntitled), "the folder's untitled file");
        await Write(before, Tabs(before).Single(tab => tab.IsUntitled), "the folder's");
        before.Close();

        MainWindow window = rig.Another();
        int servers = 0;
        await Served(window, Path.Combine(outside, "out.sh"), hosts, () => servers++);
        window.OpenFile(Path.Combine(folder, "mine.txt"));
        window.BookmarkWork.Toggle();
        Run(window, "New Untitled File");
        await Headless.Until(() => Tabs(window).Any(tab => tab.IsUntitled), "an untitled file");
        EditorTab untitled = Tabs(window).Single(tab => tab.IsUntitled);
        await Write(window, untitled, "mine");
        ServerPage page = window.ServerWork.Pages.Single();
        window.TerminalWork.New(OperatingSystem.IsWindows() ? TerminalShells.PowerShell : TerminalShells.GitBash);
        TerminalPanel panel = window.GetVisualDescendants().OfType<TerminalPanel>().Single();
        await Headless.Until(() => panel.Current is { Session: { IsRunning: true, ProcessId: not null } }, "the shell to start");
        TerminalHandle shell = panel.Current!;
        int process = shell.Session.ProcessId!.Value;
        List<EditorTab> open = Tabs(window);
        EditorTab front = (EditorTab)window.FrontTab!;
        string untitledBefore = untitled.Path;

        await OpenBy(way, window, folder);

        await Headless.Until(() => OwnFolder(window) is { } own && Paths.Same(own, folder), "the folder to open");
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        Assert.Empty(window.OwnedWindows);
        Assert.EndsWith(" - Nibbles", window.Title, StringComparison.Ordinal);
        // The same tabs, first and in their order; the folder's added after them, one open already left as it is.
        List<EditorTab> now = Tabs(window);
        Assert.Equal(open, now.Take(open.Count));
        Assert.Single(now, tab => tab.Name == "mine.txt");
        Assert.Single(now, tab => tab.Name == "kept.txt");
        Assert.Same(front, window.FrontTab);
        // The untitled text moved to the folder's place, under the next free number, and is in no other.
        Assert.False(File.Exists(untitledBefore), $"The untitled text is still in the place of no folder ({SaidOfMoving(window)})");
        Assert.Equal(Scratch.FolderOf(folder), Path.GetDirectoryName(untitled.Path));
        Assert.Equal("mine", File.ReadAllText(untitled.Path));
        Assert.Equal("the folder's", now.Single(tab => tab.IsUntitled && tab != untitled).Editor.Text);
        Assert.Equal(2, now.Where(tab => tab.IsUntitled).Select(tab => tab.UntitledNumber).Distinct().Count());
        untitled.Editor.TryExecute(EditorActions.Undo);
        Assert.Equal(string.Empty, untitled.Editor.Text);
        untitled.Editor.TryExecute(EditorActions.Redo);
        Assert.Equal("mine", untitled.Editor.Text);
        // The shell, the server's page, the bookmark and the recent file.
        Assert.Same(shell, panel.Current);
        Assert.Equal(process, shell.Session.ProcessId);
        Assert.True(shell.Session.IsRunning);
        Assert.Same(page, window.ServerWork.Pages.Single());
        Assert.Contains(window.BookmarkWork.Kept, kept => Paths.Same(kept.Path, Path.Combine(folder, "mine.txt")));
        Assert.Contains(window.RecentWork.Kept, path => Paths.Same(path, Path.Combine(folder, "mine.txt")));
        Assert.DoesNotContain(window.RecentWork.Kept, path => Paths.Same(path, Path.Combine(outside, "out.sh")));
        // Its language server was started again, for the folder.
        await Headless.Until(() => servers == 2, "the language server to start again");
        if (way == "button")
        {
            window.Tools.Show(ToolWindowIds.Explorer);
            await Pictures(window, "no-folder-filled");
        }
        await shell.EndAsync();
        window.Close();
        File.Delete(hosts);
        Delete(folder, outside, Scratch.FolderOf(folder));
    });

    [Fact]
    public Task Untitled_text_that_cannot_be_moved_stays_open_and_is_said() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        string folder = Folder("a.txt");
        MainWindow window = rig.Another();
        Run(window, "New Untitled File");
        await Headless.Until(() => Tabs(window).Count == 1, "an untitled file");
        EditorTab untitled = Tabs(window).Single();
        await Write(window, untitled, "mine");
        string from = untitled.Path;
        // A file where the folder's place for untitled text would be.
        string place = Scratch.FolderOf(folder);
        Directory.CreateDirectory(Path.GetDirectoryName(place)!);
        File.WriteAllText(place, string.Empty);

        await ((IAppWindow)window).TakeFolderAsync(folder);
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        Assert.True(Paths.Same(OwnFolder(window)!, folder));
        Assert.Same(untitled, Tabs(window).Single(tab => tab.IsUntitled));
        Assert.Equal(from, untitled.Path);
        Assert.Equal("mine", File.ReadAllText(from));
        Assert.Contains(Shown(window), text => text.Contains(untitled.Name, StringComparison.Ordinal) && text.Contains("could not be moved", StringComparison.Ordinal));
        window.Close();
        File.Delete(place);
        Delete(folder);
        ForgetWelcomeUntitled();
    });

    [Fact]
    public Task A_second_folder_asked_for_at_once_is_a_switch_like_any_other() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        string first = Folder("a.txt");
        string second = Folder("b.txt");
        MainWindow window = rig.Another();
        Run(window, "New Untitled File");
        await Headless.Until(() => Tabs(window).Count == 1, "an untitled file");
        await Write(window, Tabs(window).Single(), "mine");
        rig.Window.Held.OpenFolders = "Here";

        Task one = ((IAppWindow)window).TakeFolderAsync(first);
        string said = SaidOfMoving(window);
        Task two = ((IAppWindow)window).TakeFolderAsync(second);
        await Headless.Until(() => one.IsCompleted && two.IsCompleted, "both folders to be taken");
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        Assert.True(Paths.Same(OwnFolder(window)!, second));
        // Left with the first folder, as an untitled file of any folder is.
        Assert.True(Scratch.Existing(first).Count == 1, $"The untitled text is not in the first folder's place ({said})");
        string left = Assert.Single(Scratch.Existing(first)).Path;
        Assert.Equal("mine", File.ReadAllText(left));
        Assert.Empty(Scratch.Existing(null));
        window.Close();
        Delete(first, second, Scratch.FolderOf(first));
    });

    [Fact]
    public Task A_folder_another_window_has_comes_forward_and_this_one_stays() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        string folder = Folder("a.txt");
        MainWindow has = rig.Another(folder);
        MainWindow window = rig.Another();

        await ((IAppWindow)window).TakeFolderAsync(folder);

        Assert.Null(OwnFolder(window));
        Assert.Equal("Nibbles", window.Title);
        Assert.True(Paths.Same(OwnFolder(has)!, folder));
        window.Close();
        has.Close();
        Delete(folder);
    });

    [Fact]
    public Task Dont_ask_again_is_written_to_the_list_that_holds_the_connection() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        string folder = Folder("a.txt");
        MainWindow window = rig.Another();
        // A server's page opened with no folder holds a connection of that list, and keeps it.
        Connection connection = new(Guid.NewGuid(), "web", "example.test", 22, "user");
        rig.Owner.Connections.Save(null, connection);
        await ((IAppWindow)window).TakeFolderAsync(folder);

        await window.ConnectionWork.KeepRunsUnasked(connection);

        Assert.Empty(rig.Owner.Connections.For(folder));
        Assert.True(rig.Owner.Connections.For(null).Single(held => held.Id == connection.Id).RunsUnasked);
        rig.Owner.Connections.Delete(null, connection.Id);
        window.Close();
        Delete(folder);
    });

    [Fact]
    public Task A_terminal_stands_in_the_home_folder_until_a_folder_is_open() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        string folder = Folder("a.txt");
        string home = Path.TrimEndingDirectorySeparator(rig.Home);
        File.WriteAllText(Path.Combine(home, ".zshrc"), string.Empty);
        MainWindow window = rig.Another();
        window.TerminalWork.Variables = new Dictionary<string, string> { ["HOME"] = home, ["ZDOTDIR"] = string.Empty, ["XDG_CONFIG_HOME"] = string.Empty };
        string id = OperatingSystem.IsWindows() ? TerminalShells.PowerShell : TerminalShells.GitBash;
        TerminalPanel panel() => window.GetVisualDescendants().OfType<TerminalPanel>().Single();

        window.TerminalWork.New(id);
        TerminalHandle first = panel().Current!;
        await Stands(first.Session, home);

        await ((IAppWindow)window).TakeFolderAsync(folder);
        window.TerminalWork.New(id);
        TerminalHandle second = panel().Current!;
        Assert.NotSame(first, second);
        await Stands(second.Session, folder);

        await first.EndAsync();
        await second.EndAsync();
        window.Close();
        Delete(folder);
    });

    /// <summary>Waits for the shell's prompt, then has it write a file where it stands.</summary>
    private static async Task Stands(TerminalSession session, string folder)
    {
        // PowerShell's prompt ends in the folder; what is typed ahead of it is not run.
        await Headless.Until(() =>
        {
            string screen = session.Screen.ScreenText().Replace("\r", string.Empty).Replace("\n", string.Empty).TrimEnd();
            return OperatingSystem.IsWindows()
                ? screen.EndsWith($"{folder}>", StringComparison.OrdinalIgnoreCase)
                : screen.Length > 0 && "$#%>".Contains(screen[^1]);
        }, "the shell's prompt");
        session.TypeLine("echo here > stood.txt");
        await Headless.Until(() => File.Exists(Path.Combine(folder, "stood.txt")), $"the shell to stand in {folder}");
    }

    private static async Task OpenBy(string way, MainWindow window, string folder)
    {
        switch (way)
        {
            case "button":
                window.Tools.Show(ToolWindowIds.Explorer);
                await Headless.Until(() => OfferedButton(window) is { Bounds.Height: > 0 }, "the Explorer's button");
                window.FolderPicker = () => Task.FromResult<string?>(folder);
                Press(window, OfferedButton(window)!);
                break;
            case "menu":
                OpenFolder(window, folder);
                break;
            case "recent":
                window.FindControl<Button>("ProjectButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                await Headless.Pass(TimeSpan.FromMilliseconds(100));
                await Type(window, Path.GetFileName(folder));
                window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
                break;
            default:
                await ((IAppWindow)window).TakeFolderAsync(folder);
                break;
        }
    }

    /// <summary>Types into a tab's editor, as a person would, so that it can be undone.</summary>
    [Fact]
    public Task A_folder_that_may_not_be_listed_opens_and_keeps_its_tabs() => Headless.Run(async () =>
    {
        ForgetWelcomeUntitled();
        using Rig rig = Rig.Empty();
        string folder = Folder("kept.txt");
        string kept = Path.Combine(folder, "kept.txt");
        rig.Owner.Session.Remember(folder, new FolderState([new OpenTab(kept, 0)], kept));
        MainWindow window = rig.Another();
        Run(window, "New Untitled File");
        await Headless.Until(() => Tabs(window).Count == 1, "an untitled file");
        await Write(window, Tabs(window).Single(), "mine");
        Listed(folder, false);
        try
        {
            OpenFolder(window, folder);
            await Headless.Until(() => Tabs(window).Count == 2, "the folder's tab");
            Assert.True(Paths.Same(OwnFolder(window)!, folder));
            Assert.Contains("kept.txt", Names(window));
        }
        finally
        {
            Listed(folder, true);
        }
        window.Close();
        Assert.Contains(rig.Owner.Session.For(folder)!.Tabs, tab => Paths.Same(tab.Path, kept));
        Delete(folder, Scratch.FolderOf(folder));
    });

    /// <summary>Lets the names in a folder be read, or not; what is in it can be opened by its path either way.</summary>
    private static void Listed(string folder, bool may)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(folder, UnixFileMode.UserExecute | (may ? UnixFileMode.UserRead | UnixFileMode.UserWrite : UnixFileMode.None));
            return;
        }
        DirectoryInfo info = new(folder);
        DirectorySecurity security = info.GetAccessControl();
        FileSystemAccessRule denied = new(new SecurityIdentifier(WellKnownSidType.WorldSid, null), FileSystemRights.ListDirectory, AccessControlType.Deny);
        if (may)
        {
            security.RemoveAccessRule(denied);
        }
        else
        {
            security.AddAccessRule(denied);
        }
        info.SetAccessControl(security);
    }

    private static async Task Write(MainWindow window, EditorTab tab, string words)
    {
        await Headless.Until(() => window.FrontTab == tab && tab.Editor is { Bounds.Height: > 0 }, $"{tab.Name} to show");
        tab.Editor.Focus();
        await Type(window, words);
        await Headless.Until(() => tab.Editor.Text.Contains(words, StringComparison.Ordinal), $"\"{words}\" to be typed in {tab.Name}");
    }

    private static Button? OfferedButton(MainWindow window) => window.GetVisualDescendants().OfType<Button>()
        .FirstOrDefault(button => button.IsEffectivelyVisible && Equals(button.Content, NoFolderWords.OpenFolder));

    private static void Press(MainWindow window, Control control) =>
        Rig.Press(window, control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value);

    private static FileSystemWatcher? Watcher(MainWindow window) =>
        (FileSystemWatcher?)typeof(MainWindow).GetField("watcher", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(window);

    /// <summary>What the window says of untitled text it could not move, for a failure's message.</summary>
    private static string SaidOfMoving(MainWindow window) =>
        Shown(window).FirstOrDefault(text => text.Contains("could not be moved", StringComparison.Ordinal)) ?? "nothing is said of it";

    /// <summary>Every word the window shows: its title, its texts and its tips.</summary>
    private static List<string> Shown(MainWindow window)
    {
        List<string> shown = [window.Title ?? string.Empty];
        foreach (Control control in window.GetVisualDescendants().OfType<Control>().Where(control => control.IsEffectivelyVisible))
        {
            if (control is TextBlock text)
            {
                shown.Add(text.Text ?? string.Concat(text.Inlines?.OfType<Avalonia.Controls.Documents.Run>().Select(run => run.Text) ?? []));
            }
            if (control is TextBox box)
            {
                shown.Add(box.Text ?? string.Empty);
            }
            if (ToolTip.GetTip(control) is string tip)
            {
                shown.Add(tip);
            }
        }
        return shown;
    }

    private static async Task Pictures(MainWindow window, string name)
    {
        foreach ((ThemeVariant variant, string suffix) in new[] { (ThemeVariant.Light, string.Empty), (ThemeVariant.Dark, "-dark") })
        {
            window.RequestedThemeVariant = variant;
            await Headless.Pass(TimeSpan.FromMilliseconds(200));
            Rig.Shot(window, name + suffix);
        }
    }

    /// <summary>A file's language server running (a stand-in, over streams) and a server's page listed (the fake one).</summary>
    private static async Task Served(MainWindow window, string file, string hosts, Action? started = null)
    {
        window.LanguageServers.Hub.StandIn = kind =>
        {
            started?.Invoke();
            Pipe toServer = new();
            Pipe fromServer = new();
            // It answers every request with nothing, which introduces it, and reads what it is told.
            _ = new LspConnection(toServer.Reader.AsStream(), fromServer.Writer.AsStream());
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
    }
}
