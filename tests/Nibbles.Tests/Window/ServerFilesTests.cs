using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App.Connections;
using Nibbles.App.ServerFiles;
using Nibbles.App.Shell;
using Nibbles.Core.Files;
using Nibbles.Core.Remote;
using Nibbles.Core.State;
using Nibbles.Editor;
using Nibbles.Testing;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>A server's files in the window (R1 to R17): the page, a file in the editor, the status bar and the one login, all
/// against <see cref="FakeServer"/>, which counts every login and operation. No test here logs in to a real server.</summary>
public sealed class ServerFilesTests
{
    private const string Mark = "marker-for-the-disk-9137";

    /// <summary>One window, its server and the connection to it; what the window asks (trust, a secret, a choice) is answered
    /// here, never in a dialog.</summary>
    private sealed class Setup : IDisposable
    {
        private readonly string hostsFile = Path.Combine(Path.GetTempPath(), $"nibbles-known-{Guid.NewGuid():N}");

        private Setup(Rig rig, FakeServer server, Connection connection)
        {
            Rig = rig;
            Server = server;
            Connection = connection;
            Hosts = new KnownHosts([hostsFile], []);
            Work.Links = server;
            Work.Hosts = Hosts;
            Work.Reveal = _ => Task.FromResult("hunter2");
            Work.TrustAnswer = question =>
            {
                Asked.Add(question);
                return Task.FromResult(Trusts);
            };
            Work.ChoiceAnswer = (_, _, answers) =>
            {
                Offered.Add([.. answers]);
                return Task.FromResult<string?>(Choice(answers));
            };
        }

        public Rig Rig { get; }

        public FakeServer Server { get; }

        public Connection Connection { get; }

        public KnownHosts Hosts { get; }

        public bool Trusts { get; set; } = true;

        /// <summary>What a question with answers is told: by default, the answer that lets go of the edits.</summary>
        public Func<IReadOnlyList<string>, string?> Choice { get; set; } = answers => answers.Contains(ServerFilesWords.DontSave) ? ServerFilesWords.DontSave : null;

        public List<HostKeyQuestion> Asked { get; } = [];

        public List<IReadOnlyList<string>> Offered { get; } = [];

        public ServerFilesController Work => Rig.Window.ServerWork;

        public static Setup Open(Action<FakeServer>? prepare = null, Connection? connection = null)
        {
            FakeServer server = new();
            server.AddFile("/home/user/.bashrc", "alias ll='ls -la'\n");
            server.AddFile("/home/user/notes.txt", $"one\ntwo {Mark}\n");
            server.AddFolder("/home/user/docs");
            server.AddFile("/home/user/docs/readme.md", "# Readme\n");
            server.AddFolder("/var/www");
            server.AddLink("/home/user/www", "/var/www");
            server.AddFolder("/home/user/locked", 0x1C0, 0, 0);
            server.DenyRead("/home/user/locked");
            // The names of the numbers, as the server's own files give them.
            server.AddFile("/etc/passwd", "root:x:0:0:root:/root:/bin/bash\nuser:x:1000:1000:User:/home/user:/bin/bash\n");
            server.AddFile("/etc/group", "root:x:0:\nstaff:x:50:user\nuser:x:1000:\n");
            prepare?.Invoke(server);
            Connection made = connection ?? new Connection(Guid.NewGuid(), "web", "example.test", 22, "user");
            return new Setup(Rig.Empty(), server, made);
        }

        public async Task<ServerPage> Explore()
        {
            Work.Explore(Connection);
            ServerPage page = Work.Pages.Single(found => found.Connection == Connection);
            await Headless.Until(() => Listed(page), "the page to list");
            return page;
        }

        private static bool Listed(ServerPage page) => page.Entries.Any() || page.Said is { } said && !said.StartsWith("Connecting", StringComparison.Ordinal);

        public ListBox ListOf(ServerPage page) => page.View.GetVisualDescendants().OfType<ListBox>().First();

        public async Task Pick(ServerPage page, string name)
        {
            ListBox list = ListOf(page);
            await Headless.Until(() => list.Items.OfType<ListBoxItem>().Any(item => (item.Tag as RemoteEntry)?.Name == name), $"the row {name}");
            list.SelectedItem = list.Items.OfType<ListBoxItem>().First(item => (item.Tag as RemoteEntry)?.Name == name);
            list.ContainerFromItem(list.SelectedItem!)?.Focus();
            await Headless.Pass(TimeSpan.FromMilliseconds(30));
        }

        public async Task Enter(ServerPage page, string name)
        {
            await Pick(page, name);
            await Rig.Press(PhysicalKey.Enter);
        }

        public async Task<EditorTab> Open(ServerPage page, string name)
        {
            await Enter(page, name);
            await Headless.Until(() => Work.Files.Any(tab => tab.Name == name), $"{name} to open");
            EditorTab tab = Work.Files.First(found => found.Name == name);
            await Headless.Until(() => tab.Editor.Bounds.Height > 0, "the editor to show");
            return tab;
        }

        public async Task WaitForFolder(ServerPage page, string folder) =>
            await Headless.Until(() => page.Folder == folder && (Listed(page)), $"{folder} to be listed");

        public StatusItem Status => Rig.Window.GetVisualDescendants().OfType<StatusItem>().First(item => item.Name == "ServerStatus");

        public async Task Type(EditorTab tab, string text)
        {
            tab.Editor.Focus();
            await Headless.Pass(TimeSpan.FromMilliseconds(30));
            await Rig.Type(text);
        }

        public void Dispose()
        {
            Rig.Dispose();
            File.Delete(hostsFile);
        }
    }

    private static string[] Names(ServerPage page) => [.. page.Entries.Select(entry => entry.Name)];

    // ---- R1 to R5: the page ----

    [Fact]
    public Task A_connections_menu_has_Explore_Files_that_asks_for_its_page() => Headless.Run(async () =>
    {
        ConnectionsPanel panel = new();
        Connection connection = new(Guid.NewGuid(), "web", "example.test", 22, "user");
        panel.Show([connection]);
        Avalonia.Controls.Window host = new() { Width = 400, Height = 400, Content = panel };
        host.Show();
        try
        {
            Connection? asked = null;
            panel.ExploreRequested += raised => asked = raised;
            ListBox list = panel.GetVisualDescendants().OfType<ListBox>().First();
            await Headless.Until(() => list.Items.Count > 0, "the connection to be listed");
            list.SelectedIndex = 0;
            MenuItem explore = list.ContextMenu!.Items.OfType<MenuItem>().First(item => Avalonia.Automation.AutomationProperties.GetName(item) == ServerFilesWords.ExploreFiles);
            explore.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));

            Assert.Equal(connection, asked);
            Assert.Equal(ServerFilesWords.ExploreFiles, Avalonia.Automation.AutomationProperties.GetName(list.ContextMenu.Items.OfType<MenuItem>().First()));
        }
        finally
        {
            host.Close();
        }
    });

    [Fact]
    public Task Explore_files_opens_a_page_titled_with_the_connection_listing_home() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();

        ServerPage page = await set.Explore();

        Assert.Equal("web", page.Title);
        Assert.Same(page, set.Rig.Window.FrontTab);
        Assert.Equal("/home/user", page.Folder);
        Assert.Contains("notes.txt", Names(page));
        Assert.Equal("sftp://user@example.test/home/user", page.Path);
        set.Rig.Shot("server-page");
    });

    [Fact]
    public Task Exploring_again_brings_its_page_to_the_front() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        set.Rig.Window.OpenFile(set.Rig.PathOf("other.txt"));
        File.WriteAllText(set.Rig.PathOf("other.txt"), "x\n");
        set.Rig.Window.OpenFile(set.Rig.PathOf("other.txt"));
        await Headless.Until(() => set.Rig.Window.FrontTab is EditorTab, "the local file");

        set.Work.Explore(set.Connection);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));

        Assert.Same(page, set.Rig.Window.FrontTab);
        Assert.Single(set.Work.Pages);
        Assert.Equal(1, set.Server.Made);
    });

    [Fact]
    public Task Rows_read_as_ls_la_folders_first_hidden_shown_links_with_targets() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();

        ServerPage page = await set.Explore();

        Assert.Equal([".bashrc", "docs", "locked", "notes.txt", "www"], Names(page).Order(StringComparer.Ordinal).ToArray());
        string[] names = Names(page);
        Assert.True(Array.IndexOf(names, "docs") < Array.IndexOf(names, ".bashrc"), "Folders come first.");
        Assert.DoesNotContain("..", names);
        string text = string.Join('\n', ListOf(set, page).Items.OfType<ListBoxItem>().Select(item => string.Join(' ',
            item.GetVisualDescendants().OfType<TextBlock>().Select(block => block.Text))));
        Assert.Contains("-rw-r--r--", text);
        Assert.Contains("drwxr-xr-x", text);
        Assert.Contains(ServerFilesWords.LinkToFolder, text);
    });

    [Fact]
    public Task A_row_shows_the_owner_and_group_names_size_and_date_of_the_file() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server =>
        {
            server.AddFile("/home/user/staff.txt", "twelve bytes", uid: 1000, gid: 50);
            server.AddFile("/home/user/numbers.txt", "x", uid: 4242, gid: 4343);
        });
        ServerPage page = await set.Explore();

        string notes = RowText(set, page, "notes.txt");
        string locked = RowText(set, page, "locked");
        string staff = RowText(set, page, "staff.txt");
        string numbers = RowText(set, page, "numbers.txt");

        int size = System.Text.Encoding.UTF8.GetByteCount($"one\ntwo {Mark}\n");
        RemoteEntry entry = page.Entries.First(found => found.Name == "notes.txt");
        string date = RemoteListing.Modified(entry.Modified, DateTimeOffset.Now);
        Assert.Matches(@"^[A-Z][a-z]{2} [ \d]\d \d\d:\d\d$", date);
        Assert.Matches($@"^-rw-r--r--\s+user\s+user\s+{size} {System.Text.RegularExpressions.Regex.Escape(date)}$", notes);
        Assert.Matches(@"^drwx------\s+root\s+root\s+0 [A-Z][a-z]{2} [ \d]\d \d\d:\d\d$", locked);
        Assert.Matches(@"^-rw-r--r--\s+user\s+staff\s+12 ", staff);
        // A number with no name in the files is shown as the number, as ls -n would.
        Assert.Matches(@"^-rw-r--r--\s+4242\s+4343\s+1 ", numbers);
        set.Rig.Shot("server-page-names");
    });

    [Fact]
    public Task In_a_narrow_window_the_names_are_read_whole() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        set.Rig.Window.Width = 640;
        set.Rig.Window.Height = 480;
        ServerPage page = await set.Explore();
        await Headless.Pass(TimeSpan.FromMilliseconds(400));
        set.Rig.Shot("small-server-page");

        ListBox list = ListOf(set, page);
        Rect room = set.Rig.Of(list);
        Assert.InRange(room.Width, 200, 400);
        foreach (string name in Names(page))
        {
            TextBlock shown = list.GetVisualDescendants().OfType<TextBlock>().First(text => text.Text == name);
            Rect at = set.Rig.Of(shown);
            Assert.True(at.Width > 0 && at.Right <= room.Right, $"{name} stands at {at}, outside the list at {room}.");
            Assert.False(shown.TextLayout.TextLines.Any(line => line.HasCollapsed), $"{name} is cut.");
        }
        // The date is the last column to go, the same ones go in every row, and the tip still says them all.
        string[] left = Columns();
        Assert.All(left, text => Assert.Matches(@"^[A-Z][a-z]{2} [ \d]\d \d\d:\d\d$", text));
        Assert.All(list.Items.OfType<ListBoxItem>(), item => Assert.Matches(@"^/home/user/\S+\n[-dl][-rwxsStT]{9}\s+\w+\s+\w+\s+\d+ [A-Z][a-z]{2} [ \d]\d \d\d:\d\d$", (string)ToolTip.GetTip(item)!));

        set.Rig.Window.Width = 1100;
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        Assert.All(Columns(), text => Assert.Matches(@"^[-dl][-rwxsStT]{9}\s+\w+\s+\w+\s+\d+ [A-Z]", text));

        string[] Columns() => [.. list.GetVisualDescendants().OfType<RowColumns>().Select(row => row.Children.OfType<TextBlock>().Single().Text!)];
    });

    /// <summary>The <c>ls</c> columns the page puts before a row's name.</summary>
    private static string RowText(Setup set, ServerPage page, string name) => set.ListOf(page).Items.OfType<ListBoxItem>()
        .First(item => (item.Tag as RemoteEntry)?.Name == name)
        .GetVisualDescendants().OfType<TextBlock>().Select(block => block.Text ?? string.Empty)
        .First(text => System.Text.RegularExpressions.Regex.IsMatch(text, @"^[-dl][-rwxsStT]{9}\s"))
        .Trim();

    private static ListBox ListOf(Setup set, ServerPage page) => set.ListOf(page);

    [Fact]
    public Task A_crumb_lists_its_folder() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        PathCrumbs crumbs = page.View.GetVisualDescendants().OfType<PathCrumbs>().First();
        await set.Enter(page, "docs");
        await set.WaitForFolder(page, "/home/user/docs");

        Button home = crumbs.GetVisualDescendants().OfType<Button>().First(button => Equals(button.Content, "home") || button.GetVisualDescendants().OfType<TextBlock>().Any(block => block.Text == "home"));
        await set.Rig.Click(home);

        await set.WaitForFolder(page, "/home");
        Assert.Contains("user", Names(page));
    });

    [Fact]
    public Task Ctrl_L_and_the_empty_end_take_a_typed_path() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        set.ListOf(page).ContainerFromIndex(0)!.Focus();

        await set.Rig.Press(PhysicalKey.L, RawInputModifiers.Control);

        TextBox field = page.View.GetVisualDescendants().OfType<TextBox>().First(box => box.IsEffectivelyVisible);
        field.Text = "/var/www";
        await set.Rig.Press(PhysicalKey.Enter);
        await set.WaitForFolder(page, "/var/www");
        Assert.Equal("/var/www", page.Folder);
    });

    [Fact]
    public Task A_click_on_the_crumbs_empty_end_takes_a_typed_path_and_Escape_gives_the_crumbs_back() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        PathCrumbs crumbs = page.View.GetVisualDescendants().OfType<PathCrumbs>().First();
        int crumbed = crumbs.GetVisualDescendants().OfType<Button>().Count();
        Point end = crumbs.TranslatePoint(new Point(crumbs.Bounds.Width - 10, crumbs.Bounds.Height / 2), set.Rig.Window)!.Value;

        set.Rig.Window.MouseDown(end, MouseButton.Left);
        set.Rig.Window.MouseUp(end, MouseButton.Left);

        await Headless.Until(() => crumbs.IsTyping, "the typed path's field to stand in the crumbs' place");
        TextBox field = crumbs.GetVisualDescendants().OfType<TextBox>().First();
        Assert.Equal("/home/user", field.Text);
        field.Text = "/var/www";
        await Headless.Until(() => field.IsFocused, "the field to have the keys");

        await set.Rig.Press(PhysicalKey.Escape);

        await Headless.Until(() => !crumbs.IsTyping, "the crumbs to come back");
        Assert.Equal(crumbed, crumbs.GetVisualDescendants().OfType<Button>().Count());
        Assert.Equal("/home/user", page.Folder);
    });

    [Theory]
    [InlineData("~", "/home/user")]
    [InlineData("~/docs", "/home/user/docs")]
    [InlineData("docs", "/home/user/docs")]
    [InlineData("../../var/www", "/var/www")]
    public Task A_typed_home_or_relative_path_is_read_from_the_folder_shown(string typed, string listed) => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        set.ListOf(page).ContainerFromIndex(0)!.Focus();
        int listings = set.Server.Listings;
        await set.Rig.Press(PhysicalKey.L, RawInputModifiers.Control);
        TextBox field = page.View.GetVisualDescendants().OfType<TextBox>().First(box => box.IsEffectivelyVisible);
        field.Text = typed;

        await set.Rig.Press(PhysicalKey.Enter);

        await Headless.Until(() => set.Server.Listings > listings && page.Folder == listed && (page.Entries.Any() || page.Said == ServerFilesWords.EmptyFolder), $"{listed} to be listed");
        Assert.Equal(listed, page.Folder);
    });

    [Fact]
    public Task Enter_and_double_click_list_a_folder_and_a_link_to_one() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();

        await set.Enter(page, "docs");
        await set.WaitForFolder(page, "/home/user/docs");
        Assert.Equal(["readme.md"], Names(page));

        await set.Rig.Press(PhysicalKey.Backspace);
        await set.WaitForFolder(page, "/home/user");
        ListBoxItem link = set.ListOf(page).Items.OfType<ListBoxItem>().First(item => (item.Tag as RemoteEntry)?.Name == "www");
        await set.Pick(page, "www");
        await set.Rig.DoubleClick(link);
        await set.WaitForFolder(page, "/home/user/www");
        Assert.Equal("/home/user/www", page.Folder);
    });

    [Fact]
    public Task Backspace_and_Alt_Up_go_up() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        await set.Enter(page, "docs");
        await set.WaitForFolder(page, "/home/user/docs");

        await set.Rig.Press(PhysicalKey.Backspace);
        await set.WaitForFolder(page, "/home/user");

        await set.Enter(page, "docs");
        await set.WaitForFolder(page, "/home/user/docs");
        await set.Rig.Press(PhysicalKey.ArrowUp, RawInputModifiers.Alt);
        await set.WaitForFolder(page, "/home/user");
        Assert.Equal("/home/user", page.Folder);
    });

    [Fact]
    public Task F5_and_the_refresh_button_list_again() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        int before = set.Server.Listings;
        set.Server.AddFile("/home/user/new.txt", "n\n");

        await set.Rig.Press(PhysicalKey.F5);
        await Headless.Until(() => Names(page).Contains("new.txt"), "the folder to be listed again");

        set.Server.AddFile("/home/user/newer.txt", "n\n");
        Button refresh = page.View.GetVisualDescendants().OfType<Button>().First(button => button.GetVisualDescendants().OfType<PathIcon>().Any());
        await set.Rig.Click(refresh);
        await Headless.Until(() => Names(page).Contains("newer.txt"), "the refresh button to list again");
        Assert.True(set.Server.Listings > before);
        Assert.Equal(1, set.Server.Authentications);
    });

    [Fact]
    public Task F5_still_runs_a_script() => Headless.Run(async () =>
    {
        // The key is shared: a script in front takes it, the page in front does not run one.
        using Rig rig = await Rig.Open(OperatingSystem.IsWindows() ? "hello.ps1" : "hello.sh", "echo from-f5\n");
        AppAction run = rig.Window.Commands.First(action => action.Name == "Run Script or Selection");
        AppAction refresh = rig.Window.Commands.First(action => action.Name == ServerFilesWords.RefreshFolder);

        Assert.True(run.Can());
        Assert.False(refresh.Can());
        Assert.Equal(run.Keys, refresh.Keys);
        Assert.True(run.SharesKeys && refresh.SharesKeys);

        await rig.Press(PhysicalKey.F5);
        await Headless.Until(() => rig.Find<Nibbles.Terminal.TerminalView>() is { Session: not null, Bounds.Height: > 0 }, "the run to show");
    });

    [Fact]
    public Task Back_and_Forward_move_through_the_folders_seen() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        await set.Enter(page, "docs");
        await set.WaitForFolder(page, "/home/user/docs");
        AppAction back = set.Rig.Window.Commands.First(action => action.Name == "Back");
        AppAction forward = set.Rig.Window.Commands.First(action => action.Name == "Forward");

        Assert.True(back.Can());
        Assert.False(forward.Can());
        back.Run();
        await set.WaitForFolder(page, "/home/user");
        Assert.True(forward.Can());
        forward.Run();
        await set.WaitForFolder(page, "/home/user/docs");
        Assert.Equal("/home/user/docs", page.Folder);
    });

    [Fact]
    public Task A_denied_folder_says_the_servers_words_and_keeps_the_path() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();

        await set.Enter(page, "locked");
        await Headless.Until(() => page.Said is not null, "the page to say why");

        Assert.Contains(FakeServer.DeniedWords, page.Said);
        Assert.Equal("/home/user/locked", page.Folder);
        Assert.Empty(page.Entries);
        set.Rig.Shot("server-page-denied");
    });

    [Fact]
    public Task After_a_denied_folder_the_keys_still_go_up_and_type_a_path_with_no_click() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        PathCrumbs crumbs = page.View.GetVisualDescendants().OfType<PathCrumbs>().First();

        // Backspace, Alt+Up and Ctrl+L, each pressed where the page has just said it cannot read a folder.
        await set.Enter(page, "locked");
        await Headless.Until(() => page.Said is not null && page.View.IsKeyboardFocusWithin, "the page to say why and keep the keys");
        await set.Rig.Press(PhysicalKey.Backspace);
        await set.WaitForFolder(page, "/home/user");

        await set.Enter(page, "locked");
        await Headless.Until(() => page.Said is not null && page.View.IsKeyboardFocusWithin, "the page to say why and keep the keys");
        await set.Rig.Press(PhysicalKey.ArrowUp, RawInputModifiers.Alt);
        await set.WaitForFolder(page, "/home/user");

        await set.Enter(page, "locked");
        await Headless.Until(() => page.Said is not null && page.View.IsKeyboardFocusWithin, "the page to say why and keep the keys");
        await set.Rig.Press(PhysicalKey.L, RawInputModifiers.Control);
        await Headless.Until(() => crumbs.IsTyping, "the typed path's field");
    });

    [Fact]
    public Task A_missing_path_says_so() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        set.ListOf(page).ContainerFromIndex(0)!.Focus();
        await set.Rig.Press(PhysicalKey.L, RawInputModifiers.Control);
        page.View.GetVisualDescendants().OfType<TextBox>().First(box => box.IsEffectivelyVisible).Text = "/nowhere/at/all";

        await set.Rig.Press(PhysicalKey.Enter);

        await Headless.Until(() => page.Said is not null, "the page to say why");
        Assert.Contains("No such file", page.Said);
        Assert.Equal("/nowhere/at/all", page.Folder);

        // The field has gone with the typed path: the page still has the keys, so Alt+Up and Ctrl+L work with no click.
        await Headless.Until(() => page.View.IsKeyboardFocusWithin, "the page to keep the keys");
        await set.Rig.Press(PhysicalKey.ArrowUp, RawInputModifiers.Alt);
        await Headless.Until(() => page.Folder == "/nowhere/at", "the folder above");
        await set.Rig.Press(PhysicalKey.L, RawInputModifiers.Control);
        await Headless.Until(() => page.View.GetVisualDescendants().OfType<PathCrumbs>().First().IsTyping, "the typed path's field");
    });

    // ---- R6 to R8: a file ----

    [Fact]
    public Task A_file_opens_coloured_with_its_remote_title_and_tip() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server => server.AddFile("/home/user/nginx.conf", "worker_processes 1;\n"));
        ServerPage page = await set.Explore();

        EditorTab tab = await set.Open(page, "nginx.conf");

        Assert.True(tab.IsRemote);
        Assert.Equal("nginx.conf — user@example.test", tab.Title);
        Assert.Equal("sftp://user@example.test/home/user/nginx.conf", tab.Path);
        Assert.Equal("/home/user/nginx.conf", set.Work.RemotePathOf(tab));
        Assert.Equal("worker_processes 1;\n", tab.Editor.Text);
        Assert.Same(tab, set.Rig.Window.FrontTab);
        Assert.False(string.IsNullOrEmpty(tab.LanguageName));
        set.Rig.Shot("remote-file");
    });

    [Fact]
    public Task The_path_bar_folds_away_for_a_page_and_shows_a_remote_files_path_with_nothing_in_the_status_bar() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        MainWindow window = set.Rig.Window;
        Control row = window.FindControl<Control>("PathRow")!;
        PathCrumbs bar = window.FindControl<PathCrumbs>("Breadcrumbs")!;
        ServerPage page = await set.Explore();

        // A page has its own crumbs, so the window's bar is not an empty band over them.
        Assert.False(row.IsVisible, "The window's path bar stands empty over the page's own crumbs.");
        Assert.True(string.IsNullOrEmpty(window.StatusBarSaid()), $"The status bar says '{window.StatusBarSaid()}' of a page.");
        await set.Enter(page, "docs");
        await set.WaitForFolder(page, "/home/user/docs");
        Assert.True(string.IsNullOrEmpty(window.StatusBarSaid()), $"The status bar says '{window.StatusBarSaid()}' after the page went on.");

        await set.Rig.Press(PhysicalKey.Backspace);
        await set.WaitForFolder(page, "/home/user");
        await set.Open(page, "notes.txt");

        Assert.True(row.IsVisible);
        Assert.Equal(["/", "home", "user", "notes.txt"], bar.GetVisualDescendants().OfType<Button>().Select(button => (string)button.Content!));
        Assert.True(string.IsNullOrEmpty(window.StatusBarSaid()), $"The status bar says '{window.StatusBarSaid()}' of a remote file.");

        window.ShowTab(page);
        await Headless.Until(() => !row.IsVisible, "the bar to fold away again");

        // A local file's bar is its own again.
        string local = set.Rig.PathOf("local.txt");
        File.WriteAllText(local, "x\n");
        window.OpenFile(local);
        await Headless.Until(() => window.FrontTab is EditorTab { IsRemote: false }, "the local file");
        Assert.True(row.IsVisible);
        Assert.Contains("local.txt", bar.GetVisualDescendants().OfType<Button>().Select(button => (string)button.Content!));
    });

    [Fact]
    public Task A_file_over_the_limit_is_refused_before_it_is_read() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server => server.AddFile("/home/user/big.log", new byte[(int)RemoteLimits.LargestFile + 1]));
        ServerPage page = await set.Explore();
        int reads = set.Server.Reads;

        await set.Enter(page, "big.log");

        await Headless.Until(() => set.Rig.Window.StatusBarSaid() is { Length: > 0 }, "the refusal to be said");
        Assert.Empty(set.Work.Files);
        Assert.Equal(reads, set.Server.Reads);
        Assert.Contains("big.log", set.Rig.Window.StatusBarSaid());
    });

    [Fact]
    public Task A_file_that_is_not_text_is_refused() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server => server.AddFile("/home/user/blob.bin", [0, 1, 2, 0, 0, 255, 254, 0, 0, 0, 7]));
        ServerPage page = await set.Explore();

        await set.Enter(page, "blob.bin");

        await Headless.Until(() => set.Rig.Window.StatusBarSaid() is { Length: > 0 }, "the refusal to be said");
        Assert.Empty(set.Work.Files);
        Assert.Contains("not a text file", set.Rig.Window.StatusBarSaid(), StringComparison.OrdinalIgnoreCase);
    });

    [Fact]
    public Task Ctrl_S_writes_through_the_same_session() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "notes.txt");
        int logins = set.Server.Authentications;
        await set.Type(tab, "added ");

        await set.Rig.Press(PhysicalKey.S, RawInputModifiers.Control);

        await Headless.Until(() => !tab.Dirty, "the save to finish");
        Assert.StartsWith("added one", set.Server.Text("/home/user/notes.txt"), StringComparison.Ordinal);
        Assert.Equal(logins, set.Server.Authentications);
        Assert.Equal(1, set.Server.Authentications);
    });

    [Fact]
    public Task Typing_never_writes_by_itself() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "notes.txt");
        string before = set.Server.Text("/home/user/notes.txt");
        int writes = set.Server.Writes;

        await set.Type(tab, "typed ");
        await Headless.Pass(Timing.Autosave * 3);
        page.View.Focus();
        await Headless.Pass(Timing.Autosave * 2);

        Assert.True(tab.Dirty);
        Assert.Equal(before, set.Server.Text("/home/user/notes.txt"));
        Assert.Equal(writes, set.Server.Writes);
    });

    [Fact]
    public Task A_file_changed_on_the_server_asks_before_overwriting() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "notes.txt");
        await set.Type(tab, "mine ");
        set.Server.Change("/home/user/notes.txt", "theirs\n");
        set.Choice = answers => ServerFilesWords.Overwrite;

        await set.Rig.Press(PhysicalKey.S, RawInputModifiers.Control);

        await Headless.Until(() => !tab.Dirty, "the save after the answer");
        Assert.Contains(set.Offered, answers => answers.Contains(ServerFilesWords.Overwrite) && answers.Contains(ServerFilesWords.ReloadFromServer));
        Assert.StartsWith("mine ", set.Server.Text("/home/user/notes.txt"), StringComparison.Ordinal);
    });

    [Fact]
    public Task A_refused_write_says_so_and_keeps_the_edits() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server =>
        {
            server.NoPosixRename = true;
            server.DenyWrite("/home/user/notes.txt");
        });
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "notes.txt");
        await set.Type(tab, "mine ");

        await set.Rig.Press(PhysicalKey.S, RawInputModifiers.Control);

        await Headless.Until(() => tab.Problem is not null, "the refusal to be said");
        Assert.True(tab.Dirty);
        Assert.Contains("mine ", tab.Editor.Text);
        Assert.Contains(FakeServer.DeniedWords, tab.Problem, StringComparison.OrdinalIgnoreCase);
        Assert.StartsWith("one", set.Server.Text("/home/user/notes.txt"), StringComparison.Ordinal);
    });

    [Fact]
    public Task Closing_a_changed_remote_tab_asks() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "notes.txt");
        await set.Type(tab, "mine ");
        set.Choice = _ => null;

        set.Rig.Window.CloseTab(tab);
        await Headless.Pass(TimeSpan.FromMilliseconds(200));

        Assert.Contains(set.Offered, answers => answers.Contains(ServerFilesWords.Save) && answers.Contains(ServerFilesWords.DontSave));
        Assert.Contains(tab, set.Rig.Window.OpenTabs);
        set.Choice = answers => ServerFilesWords.DontSave;
        set.Rig.Window.CloseTab(tab);
        await Headless.Until(() => !set.Rig.Window.OpenTabs.Contains(tab), "the tab to close");
        Assert.StartsWith("one", set.Server.Text("/home/user/notes.txt"), StringComparison.Ordinal);
    });

    [Fact]
    public Task Nothing_remote_is_written_to_disk() => Headless.Run(async () =>
    {
        DateTime start = DateTime.UtcNow.AddSeconds(-1);
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "notes.txt");
        await set.Type(tab, "more ");
        await set.Rig.Press(PhysicalKey.S, RawInputModifiers.Control);
        await Headless.Until(() => !tab.Dirty, "the save to finish");
        set.Rig.Window.CloseTab(tab);
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        await set.Rig.Reopen(keepSession: true);

        // The settings folder, the test's own, and what the temp folder was given since the start (a file nobody here made is
        // not read past the marker, which only this test's file holds).
        List<string> found = [];
        EnumerationOptions all = new() { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        foreach (string root in new[] { DataFolder.Root, set.Rig.PathOf(string.Empty), Path.GetTempPath() }.Where(Directory.Exists))
        {
            bool temp = Paths.Same(root, Path.GetTempPath());
            foreach (string file in Directory.EnumerateFiles(root, "*", all))
            {
                try
                {
                    FileInfo info = new(file);
                    if (temp && (info.LastWriteTimeUtc < start || info.Length > 4_000_000))
                    {
                        continue;
                    }
                    string text = File.ReadAllText(file);
                    if (text.Contains(Mark, StringComparison.Ordinal) || !temp && text.Contains("example.test", StringComparison.Ordinal) && text.Contains("sftp://", StringComparison.Ordinal))
                    {
                        found.Add(file);
                    }
                }
                catch (IOException)
                {
                    // A file in use is not one of ours.
                }
                catch (UnauthorizedAccessException)
                {
                    // Nor is one that may not be read.
                }
            }
        }
        Assert.True(found.Count == 0, "A remote file's contents or place reached the disk: " + string.Join(", ", found.Distinct()));
    });

    [Fact]
    public Task Remote_tabs_and_pages_are_not_restored() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        await set.Open(page, "notes.txt");
        int logins = set.Server.Attempts;
        int sessions = set.Server.Made;

        await set.Rig.Reopen(keepSession: true);
        await Headless.Pass(TimeSpan.FromMilliseconds(300));

        // Nothing is reopened, so nothing logs in again: the new window holds no session, and the server saw no login.
        Assert.Equal(0, set.Work.Sessions);
        Assert.Equal(logins, set.Server.Attempts);
        Assert.Equal(sessions, set.Server.Made);
        Assert.Equal(1, set.Server.Authentications);
        Assert.Empty(set.Work.Pages);
        Assert.DoesNotContain(set.Rig.Window.OpenTabs, tab => tab is ServerPage || tab is EditorTab { IsRemote: true });
        Assert.Empty(set.Rig.Window.ServerWork.Pages);
        string session = File.Exists(Nibbles.App.Windows.WindowsController.SessionFile) ? File.ReadAllText(Nibbles.App.Windows.WindowsController.SessionFile) : string.Empty;
        Assert.DoesNotContain("sftp://", session, StringComparison.Ordinal);
    });

    // ---- R9 to R12: one login ----

    [Fact]
    public Task One_login_for_a_page_ten_listings_two_files_and_a_save() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        for (int each = 0; each < 5; each++)
        {
            await set.Enter(page, "docs");
            await set.WaitForFolder(page, "/home/user/docs");
            await set.Rig.Press(PhysicalKey.Backspace);
            await set.WaitForFolder(page, "/home/user");
        }
        EditorTab notes = await set.Open(page, "notes.txt");
        set.Work.Explore(set.Connection);
        await set.Open(page, ".bashrc");
        await set.Type(notes, "x ");
        await set.Rig.Press(PhysicalKey.S, RawInputModifiers.Control);
        await Headless.Until(() => !notes.Dirty, "the save to finish");

        Assert.Equal(1, set.Server.Authentications);
        Assert.Equal(1, set.Server.Made);
        Assert.Equal(1, set.Work.Sessions);
    });

    [Fact]
    public Task Closing_the_last_page_and_file_closes_the_session() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        EditorTab file = await set.Open(page, "notes.txt");
        int logins = set.Server.Authentications;

        set.Rig.Window.CloseTab(page);
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        Assert.Equal(1, set.Work.Sessions);

        set.Rig.Window.CloseTab(file);
        await Headless.Until(() => set.Work.Sessions == 0, "the session to close");
        Assert.Equal(logins, set.Server.Authentications);
        Assert.Equal(RemoteTiming.KeepAlive, set.Server.KeepAlive);
    });

    [Fact]
    public Task A_refused_login_is_tried_once_and_says_why() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server => server.RefuseLogin = "Permission denied (publickey).");

        ServerPage page = await set.Explore();

        Assert.Contains("Permission denied (publickey).", page.Said);
        int attempts = set.Server.Attempts;
        await set.Rig.Press(PhysicalKey.F5);
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        Assert.Equal(attempts, set.Server.Attempts);

        set.Server.RefuseLogin = null;
        Button again = page.View.GetVisualDescendants().OfType<Button>().First(button => Equals(button.Content, ServerFilesWords.TryAgainLink)
            || button.GetVisualDescendants().OfType<TextBlock>().Any(block => block.Text == ServerFilesWords.TryAgainLink));
        await set.Rig.Click(again);
        await Headless.Until(() => page.Entries.Any(), "the page to list after Try Again");
        Assert.Equal(attempts + 1, set.Server.Attempts);
    });

    [Fact]
    public Task A_dropped_session_is_not_reconnected_by_itself() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "notes.txt");
        await set.Type(tab, "mine ");

        set.Server.Drop();
        await Headless.Until(() => set.Status.Text?.StartsWith("Disconnected", StringComparison.Ordinal) == true, "the status bar to say so");

        // Listing and saving after the drop are refused and say so: neither logs in again.
        set.Rig.Window.ShowTab(page);
        await Headless.Until(() => set.Rig.Window.FrontTab == page, "the page to come to the front");
        await set.Rig.Press(PhysicalKey.F5);
        await Headless.Until(() => page.Said is not null, "the page to say it is disconnected");
        set.Rig.Shot("server-page-disconnected");
        set.Rig.Window.ShowTab(tab);
        await Headless.Until(() => set.Rig.Window.FrontTab == tab, "the file to come to the front");
        tab.Editor.Focus();
        await set.Rig.Press(PhysicalKey.S, RawInputModifiers.Control);
        await Headless.Until(() => tab.Problem is not null, "the refused save to be said");
        await Headless.Pass(TimeSpan.FromMilliseconds(300));

        Assert.True(tab.Dirty);
        Assert.StartsWith("one", set.Server.Text("/home/user/notes.txt"), StringComparison.Ordinal);
        Assert.Equal(1, set.Server.Attempts);
        Assert.Equal(1, set.Server.Authentications);
    });

    [Fact]
    public Task Reconnect_is_one_login() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        set.Server.Drop();
        await Headless.Until(() => set.Status.Text?.StartsWith("Disconnected", StringComparison.Ordinal) == true, "the status bar to say so");
        AppAction reconnect = set.Rig.Window.Commands.First(action => action.Name == ServerFilesWords.Reconnect);
        Assert.True(reconnect.Can());

        reconnect.Run();

        await Headless.Until(() => set.Status.Text?.StartsWith("Connected", StringComparison.Ordinal) == true, "the reconnect");
        Assert.Equal(2, set.Server.Authentications);
        Assert.Equal(2, set.Server.Attempts);
        await Headless.Until(() => page.Entries.Any(), "the page to list again");
    });

    [Fact]
    public Task An_unknown_key_is_asked_once_and_added() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();

        ServerPage page = await set.Explore();
        set.Server.Drop();
        await Headless.Until(() => set.Status.Text?.StartsWith("Disconnected", StringComparison.Ordinal) == true, "the status bar to say so");
        set.Work.Reconnect(set.Connection);
        await Headless.Until(() => set.Server.Authentications == 2, "the reconnect to log in");
        await Headless.Until(() => set.Status.Text == ServerFilesWords.Connected("user@example.test"), "the reconnect to finish");

        Assert.Single(set.Asked);
        Assert.Equal(HostKeyStatus.Known, set.Hosts.Check("example.test", 22, set.Server.HostKeyType, set.Server.HostKey).Status);
        Assert.Equal("/home/user", page.Folder);
    });

    [Fact]
    public Task A_changed_key_is_refused_without_asking() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        set.Hosts.Add("example.test", 22, set.Server.HostKeyType, System.Text.Encoding.ASCII.GetBytes("another-key"));

        ServerPage page = await set.Explore();

        Assert.Empty(set.Asked);
        Assert.NotNull(page.Said);
        Assert.Empty(page.Entries);
        Assert.Equal(0, set.Server.Authentications);
    });

    [Fact]
    public Task The_saved_secret_is_given_once_and_never_written() => Headless.Run(async () =>
    {
        Connection connection = new(Guid.NewGuid(), "web", "example.test", 22, "user", null, "file:");
        using Setup set = Setup.Open(server => server.Password = "hunter2", connection);
        string before = SnapshotOfData();

        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "notes.txt");
        await set.Type(tab, "x ");
        await set.Rig.Press(PhysicalKey.S, RawInputModifiers.Control);
        await Headless.Until(() => !tab.Dirty, "the save to finish");

        Assert.Equal(["hunter2"], set.Server.SecretsGiven);
        Assert.DoesNotContain("hunter2", SnapshotOfData(), StringComparison.Ordinal);
        Assert.DoesNotContain("hunter2", before, StringComparison.Ordinal);
    });

    private static string SnapshotOfData() => Directory.Exists(DataFolder.Root)
        ? string.Concat(Directory.EnumerateFiles(DataFolder.Root, "*", SearchOption.AllDirectories).Where(file => !file.EndsWith("secrets.json", StringComparison.Ordinal)).Select(file =>
        {
            try
            {
                return File.ReadAllText(file);
            }
            catch (IOException)
            {
                return string.Empty;
            }
        }))
        : string.Empty;

    // ---- R13: the status bar ----

    [Fact]
    public Task The_status_bar_says_connecting_connected_and_disconnected() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        set.Server.HoldLogins();

        set.Work.Explore(set.Connection);
        await Headless.Until(() => set.Status.IsEffectivelyVisible && set.Status.Text == ServerFilesWords.Connecting("user@example.test"), "Connecting to be said");
        Assert.True(set.Status.Working);

        set.Server.ReleaseLogins();
        await Headless.Until(() => set.Status.Text == ServerFilesWords.Connected("user@example.test"), "Connected to be said");
        Assert.False(set.Status.Working);

        set.Server.Drop();
        await Headless.Until(() => set.Status.Text == ServerFilesWords.Disconnected("user@example.test"), "Disconnected to be said");
        await set.Rig.Click(set.Status);
        await Headless.Until(() => set.Status.Text == ServerFilesWords.Connected("user@example.test"), "the click to reconnect");
    });

    [Fact]
    public Task The_page_and_a_file_are_shot_in_light_and_dark() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server => server.AddFile("/home/user/nginx.conf", "worker_processes 1;\nevents { worker_connections 64; }\n"));
        set.Rig.Window.ChooseTheme("Passenger");
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "nginx.conf");
        foreach ((Avalonia.Styling.ThemeVariant variant, string name) in new[] { (Avalonia.Styling.ThemeVariant.Light, "light"), (Avalonia.Styling.ThemeVariant.Dark, "dark") })
        {
            set.Rig.Window.RequestedThemeVariant = variant;
            set.Work.Explore(set.Connection);
            await Headless.Pass(TimeSpan.FromMilliseconds(200));
            set.Rig.Shot($"server-page-{name}");

            await set.Enter(page, "locked");
            await Headless.Until(() => page.Said is not null, "the page to say why");
            set.Rig.Shot($"server-page-denied-{name}");
            // Up by the key, with no click: the page keeps the keys after a folder it cannot read.
            await Headless.Until(() => page.View.IsKeyboardFocusWithin, "the page to keep the keys");
            await set.Rig.Press(PhysicalKey.ArrowUp, RawInputModifiers.Alt);
            await set.WaitForFolder(page, "/home/user");

            set.Server.Drop();
            await Headless.Until(() => set.Status.Text?.StartsWith("Disconnected", StringComparison.Ordinal) == true, "Disconnected");
            set.Rig.Shot($"server-page-disconnected-{name}");
            set.Work.Reconnect(set.Connection);
            await Headless.Until(() => set.Status.Text?.StartsWith("Connected", StringComparison.Ordinal) == true, "Connected");
            await Headless.Until(() => page.Entries.Any(), "the page to list again");

            set.Rig.Window.ShowTab(tab);
            await Headless.Pass(TimeSpan.FromMilliseconds(200));
            set.Rig.Shot($"remote-file-{name}");
        }
        Assert.True(tab.IsRemote);
    });

    // ---- R16, R17: the save's words ----

    [Fact]
    public Task Saving_says_when_and_why_it_was_written_in_place() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server => server.AddFile("/home/user/theirs.conf", "a\n", uid: 0, gid: 0, mode: 0x1A4));
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "theirs.conf");
        await set.Type(tab, "b ");

        await set.Rig.Press(PhysicalKey.S, RawInputModifiers.Control);

        await Headless.Until(() => !tab.Dirty, "the save to finish");
        string said = set.Rig.Window.StatusBarSaid() ?? string.Empty;
        Assert.Contains("theirs.conf", said);
        Assert.Contains("in place", said, StringComparison.OrdinalIgnoreCase);
    });

    [Fact]
    public Task A_temporary_file_left_by_a_drop_is_removed_after_Reconnect() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "notes.txt");
        await set.Type(tab, "b ");
        set.Server.DropMidWrite(3);

        await set.Rig.Press(PhysicalKey.S, RawInputModifiers.Control);
        await Headless.Until(() => tab.Problem is not null, "the drop to be said");
        Assert.True(tab.Dirty);

        set.Work.Reconnect(set.Connection);
        await Headless.Until(() => set.Work.LeftBehind.Count == 0 || set.Server.Names("/home/user").All(name => !name.EndsWith(".tmp", StringComparison.Ordinal)), "the temporary file to go");
        Assert.DoesNotContain(set.Server.Names("/home/user"), name => name.EndsWith(".tmp", StringComparison.Ordinal));
        Assert.StartsWith("one", set.Server.Text("/home/user/notes.txt"), StringComparison.Ordinal);
    });

    [Fact]
    public Task A_failed_save_offers_Restore_after_Reconnect() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server => server.AddFile("/home/user/theirs.conf", "a\n", uid: 0, gid: 0, mode: 0x1A4));
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "theirs.conf");
        await set.Type(tab, "b ");
        set.Server.DropMidWrite(1, overFile: true);

        await set.Rig.Press(PhysicalKey.S, RawInputModifiers.Control);
        await Headless.Until(() => tab.Problem is not null, "the drop to be said");
        Assert.NotEmpty(set.Work.LeftBehind);

        set.Work.Reconnect(set.Connection);
        await Headless.Until(() => set.Work.Choices(tab).Any(choice => choice.Label == ServerFilesWords.Restore), "Restore to be offered");
        set.Rig.Window.ShowTab(tab);
        await Headless.Until(() => set.Rig.Window.FrontTab == tab, "the file to come to the front");

        // Restore is pressed in the banner over the file, and the server's file is as it was before the save.
        Button restore = await BannerButton(set, ServerFilesWords.Restore);
        await set.Rig.Click(restore);

        await Headless.Until(() => set.Server.Text("/home/user/theirs.conf") == "a\n" && tab.Editor.Text == "a\n", "the file to be put back and read again");
        Assert.DoesNotContain(set.Server.Names("/home/user"), name => name.Contains(".nibbles-", StringComparison.Ordinal));
        Assert.Empty(set.Work.LeftBehind);
    });

    /// <summary>The button of that name in the banner over the editor, once the window shows one.</summary>
    private static async Task<Button> BannerButton(Setup set, string label)
    {
        Func<Button?> find = () => set.Rig.Window.GetVisualDescendants().OfType<Banner>().Where(banner => banner.IsEffectivelyVisible)
            .SelectMany(banner => banner.GetVisualDescendants().OfType<Button>()).FirstOrDefault(button => Equals(button.Content, label));
        await Headless.Until(() => find() is not null, $"the {label} button");
        return find()!;
    }

    [Fact]
    public Task A_read_back_that_differs_keeps_the_tab_dirty_and_says_so() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "notes.txt");
        await set.Type(tab, "b ");
        set.Server.ReadBackDiffers("/home/user/notes.txt");

        await set.Rig.Press(PhysicalKey.S, RawInputModifiers.Control);

        await Headless.Until(() => tab.Problem is not null, "the difference to be said");
        Assert.True(tab.Dirty);
        Assert.Contains("b ", tab.Editor.Text);
    });

    [Fact]
    public Task No_backup_is_said_where_the_folder_is_not_writable() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server =>
        {
            server.AddFolder("/home/user/ro");
            server.AddFile("/home/user/ro/a.conf", "a\n");
            server.Unwritable("/home/user/ro");
        });
        ServerPage page = await set.Explore();
        await set.Enter(page, "ro");
        await set.WaitForFolder(page, "/home/user/ro");
        EditorTab tab = await set.Open(page, "a.conf");
        await set.Type(tab, "b ");

        await set.Rig.Press(PhysicalKey.S, RawInputModifiers.Control);

        await Headless.Until(() => !tab.Dirty, "the save to finish");
        string said = set.Rig.Window.StatusBarSaid() ?? string.Empty;
        Assert.Contains("no backup", said, StringComparison.OrdinalIgnoreCase);
        Assert.StartsWith("b ", set.Server.Text("/home/user/ro/a.conf"), StringComparison.Ordinal);
    });
}

internal static class ServerFilesTestsWindow
{
    /// <summary>What the status bar says in its own words.</summary>
    public static string? StatusBarSaid(this MainWindow window) => window.GetVisualDescendants().OfType<StatusBar>().First().Said;
}
