using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App.ServerFiles;
using Nibbles.Core.Remote;
using Nibbles.Editor;
using Nibbles.Testing;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The run bits and what the page offers about running a script (R4 of the server scripts ledger, and the page's part
/// of R1, R2 and R10): Make Executable and Remove Executable for one row or many, the items Run, Make Executable and Run and
/// Set Arguments…, the header's Terminal, and the events the page raises for them, all against <see cref="FakeServer"/>. The
/// page only raises: nothing here starts a terminal.</summary>
public sealed class ServerModesTests
{
    private const int Plain = 0x1A4;      // 0644
    private const int Executable = 0x1ED; // 0755
    private const int Private = 0x180;    // 0600
    private const int PrivateRun = 0x1C0; // 0700

    private static ServerChangesTests.Setup Open(Action<FakeServer>? prepare = null) => ServerChangesTests.Setup.Open(prepare);

    private static string? Said(ServerChangesTests.Setup set) => set.Rig.Window.GetVisualDescendants().OfType<StatusBar>().First().Said;

    private static string Column(ServerPage page, string name) => ServerChangesTests.Setup.ListOf(page).Items.OfType<ListBoxItem>()
        .First(item => (item.Tag as RemoteEntry)?.Name == name)
        .GetVisualDescendants().OfType<TextBlock>().Select(block => block.Text ?? string.Empty)
        .First(text => System.Text.RegularExpressions.Regex.IsMatch(text, @"^[-dl][-rwxsStT]{9}\s"))[..10];

    /// <summary>The items of the page's menu for the rows chosen, in order: it opens, is read and closes.</summary>
    private static async Task<MenuItem[]> Menu(ServerChangesTests.Setup set, ServerPage page)
    {
        ContextMenu menu = ServerChangesTests.Setup.ListOf(page).ContextMenu!;
        await set.Rig.RightClick(ServerChangesTests.Setup.ListOf(page).Items.OfType<ListBoxItem>().First(item => item.IsSelected));
        await Headless.Pass(TimeSpan.FromMilliseconds(60));
        menu.Close();
        return [.. menu.Items.OfType<MenuItem>()];
    }

    private static string[] Names(IEnumerable<MenuItem> items) => [.. items.Select(item => AutomationProperties.GetName(item)).OfType<string>()];

    private static async Task Type(ServerChangesTests.Setup set, EditorTab tab, string text)
    {
        tab.Editor.Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(30));
        await set.Rig.Type(text);
    }

    private static MenuItem Find(IEnumerable<MenuItem> items, string name) => items.First(item => AutomationProperties.GetName(item) == name);

    private static void Click(MenuItem item) => ServerChangesTests.Setup.Click(item);

    // ---- R4: the run bits ----

    [Fact]
    public Task Make_Executable_adds_x_where_readable_for_one_and_many_and_the_column_shows_it() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Open(server =>
        {
            server.AddFile("/home/user/a.txt", "a", Plain);
            server.AddFile("/home/user/b.txt", "b", Private);
            server.AddFile("/home/user/c.txt", "c", 0x1A0); // 0640
        });
        ServerPage page = await set.Explore();

        await set.Pick(page, "a.txt");
        Assert.Equal("-rw-r--r--", Column(page, "a.txt"));
        Click(Find(await Menu(set, page), ServerFilesWords.MakeExecutable));
        await Headless.Until(() => Column(page, "a.txt") == "-rwxr-xr-x", "the column to show the run bits");
        Assert.Equal(Executable, set.Server.ModeOf("/home/user/a.txt"));
        Assert.Equal("Made a.txt executable", Said(set));
        Assert.Equal(["a.txt"], page.ChosenNames);

        await set.Pick(page, "b.txt", "c.txt");
        Click(Find(await Menu(set, page), ServerFilesWords.MakeExecutable));
        await Headless.Until(() => Column(page, "c.txt") == "-rwxr-x---", "the many to change");
        Assert.Equal(PrivateRun, set.Server.ModeOf("/home/user/b.txt"));
        Assert.Equal(0x1E8, set.Server.ModeOf("/home/user/c.txt")); // 0750
        Assert.Equal("Made 2 files executable", Said(set));
        Assert.Equal(["b.txt", "c.txt"], page.ChosenNames);
    });

    [Fact]
    public Task Remove_Executable_takes_all_three() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Open(server => server.AddFile("/home/user/run.sh", "x", Executable));
        ServerPage page = await set.Explore();
        await set.Pick(page, "run.sh");

        MenuItem[] items = await Menu(set, page);
        Assert.DoesNotContain(ServerFilesWords.MakeExecutable, Names(items));
        Click(Find(items, ServerFilesWords.RemoveExecutable));
        await Headless.Until(() => Column(page, "run.sh") == "-rw-r--r--", "the run bits to go");

        Assert.Equal(Plain, set.Server.ModeOf("/home/user/run.sh"));
        Assert.Equal("Made run.sh not executable", Said(set));
    });

    [Fact]
    public Task A_mix_offers_both_and_each_changes_only_its_own() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Open(server =>
        {
            server.AddFile("/home/user/on.sh", "x", Executable);
            server.AddFile("/home/user/off.sh", "x", Plain);
            server.AddFile("/home/user/partly.sh", "x", 0x1E4); // 0744
        });
        ServerPage page = await set.Explore();
        await set.Pick(page, "on.sh", "off.sh", "partly.sh");

        MenuItem[] items = await Menu(set, page);
        Assert.Contains(ServerFilesWords.MakeExecutable, Names(items));
        Assert.Contains(ServerFilesWords.RemoveExecutable, Names(items));

        int before = set.Server.Count("mode");
        Click(Find(items, ServerFilesWords.MakeExecutable));
        await Headless.Until(() => set.Server.ModeOf("/home/user/off.sh") == Executable, "the file without it to change");
        await Headless.Until(() => Column(page, "partly.sh") == "-rwxr-xr-x", "the partly executable to change");
        Assert.Equal(before + 2, set.Server.Count("mode"));
        Assert.Equal(Executable, set.Server.ModeOf("/home/user/on.sh"));

        // Now all three have a run bit, so Remove Executable takes it from all three and Make Executable has nothing to do.
        await set.Pick(page, "on.sh", "off.sh", "partly.sh");
        items = await Menu(set, page);
        Assert.DoesNotContain(ServerFilesWords.MakeExecutable, Names(items));
        Click(Find(items, ServerFilesWords.RemoveExecutable));
        await Headless.Until(() => Column(page, "on.sh") == "-rw-r--r--", "the run bits to go");
        Assert.Equal(Plain, set.Server.ModeOf("/home/user/off.sh"));
    });

    [Fact]
    public Task A_refusal_says_the_servers_words_and_the_rest_go_on() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Open(server =>
        {
            // The fake refuses a mode holding setuid, setgid or sticky, which Make Executable keeps.
            server.AddFile("/home/user/a-held.sh", "x", 0x800 | Plain);
            server.AddFile("/home/user/b-free.sh", "x", Plain);
            server.AddFile("/home/user/c-free.sh", "x", Plain);
            server.RefuseMode = true;
        });
        ServerPage page = await set.Explore();
        await set.Pick(page, "a-held.sh", "b-free.sh", "c-free.sh");

        Click(Find(await Menu(set, page), ServerFilesWords.MakeExecutable));
        await Headless.Until(() => Said(set)?.StartsWith("Made 2 of 3", StringComparison.Ordinal) == true, "the words");

        Assert.Equal("Made 2 of 3 executable. a-held.sh: The server would not set that mode.", Said(set));
        Assert.Equal(Executable, set.Server.ModeOf("/home/user/b-free.sh"));
        Assert.Equal(Executable, set.Server.ModeOf("/home/user/c-free.sh"));
        Assert.Equal(0x800 | Plain, set.Server.ModeOf("/home/user/a-held.sh"));
    });

    [Fact]
    public Task Each_file_is_read_fresh_and_a_file_changed_meanwhile_gets_its_own_mode() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Open(server => server.AddFile("/home/user/job.sh", "x", Plain));
        ServerPage page = await set.Explore();
        await set.Pick(page, "job.sh");
        MenuItem[] items = await Menu(set, page);

        // Another login made it 0600 after the page listed it: the run bit comes from what the server has now.
        set.Server.AddFile("/home/user/job.sh", "x", Private);
        Click(Find(items, ServerFilesWords.MakeExecutable));
        await Headless.Until(() => set.Server.ModeOf("/home/user/job.sh") == PrivateRun, "the mode to be set from the fresh one");
    });

    [Fact]
    public Task Folders_and_links_have_no_modes_here_and_an_unreadable_file_cannot_be_made_executable() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Open(server => server.AddFile("/home/user/sealed.sh", "x", 0));
        ServerPage page = await set.Explore();

        await set.Pick(page, "docs");
        MenuItem make = Find(await Menu(set, page), ServerFilesWords.MakeExecutable);
        Assert.False(make.IsEnabled);
        Assert.Equal(ServerFilesWords.OnlyFilesHaveModes, ToolTip.GetTip(make));

        await set.Pick(page, "www");
        Assert.False(Find(await Menu(set, page), ServerFilesWords.MakeExecutable).IsEnabled);

        await set.Pick(page, "sealed.sh");
        make = Find(await Menu(set, page), ServerFilesWords.MakeExecutable);
        Assert.False(make.IsEnabled);
        Assert.Equal(ServerFilesWords.NoOneMayRead, ToolTip.GetTip(make));
        Assert.Equal(0, set.Server.Count("mode"));
    });

    [Fact]
    public Task MakeExecutableAsync_sets_the_bit_reads_it_back_and_a_refusal_says_the_servers_words() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Open(server =>
        {
            server.AddFile("/home/user/go.sh", "x", Plain);
            server.AddFile("/home/user/held.sh", "x", 0x800 | Plain);
            server.AddFile("/home/user/sealed.sh", "x", 0);
            server.RefuseMode = true;
        });
        ServerPage page = await set.Explore();

        RemoteEntry? now = await set.Work.MakeExecutableAsync(set.Connection, "/home/user/go.sh");
        Assert.Equal(Executable, now?.Mode);
        await Headless.Until(() => Column(page, "go.sh") == "-rwxr-xr-x", "the page to list the change");

        Assert.Null(await set.Work.MakeExecutableAsync(set.Connection, "/home/user/held.sh"));
        Assert.Equal("Could not make held.sh executable: The server would not set that mode.", Said(set));
        Assert.Equal(0x800 | Plain, set.Server.ModeOf("/home/user/held.sh"));

        // Nothing readable: it changes nothing, and the caller sees the mode as it is and asks MayRun.
        RemoteEntry? sealedNow = await set.Work.MakeExecutableAsync(set.Connection, "/home/user/sealed.sh");
        Assert.Equal(0, sealedNow?.Mode);
        Assert.Equal(0, set.Server.ModeOf("/home/user/sealed.sh"));
    });

    // ---- R1, R2: what the menu offers ----

    private static ServerChangesTests.Setup Scripts() => Open(server =>
    {
        server.AddFile("/home/user/mine.sh", "#!/bin/sh\n", Executable);                   // owner runs
        server.AddFile("/home/user/plain.sh", "#!/bin/sh\n", Plain);                       // none may run
        server.AddFile("/home/user/theirs.sh", "#!/bin/sh\n", 0x1E8, 2000, 1000);          // 0750: group member runs
        server.AddFile("/home/user/others.sh", "#!/bin/sh\n", 0x1C5, 2000, 3000);          // 0705: others run
        server.AddFile("/home/user/blocked.sh", "#!/bin/sh\n", 0x41, 1000, 1000);          // 0101: owner has no read
        server.AddFile("/home/user/group-only.sh", "#!/bin/sh\n", 0x1C8, 2000, 3000);      // 0710: group, not this login's
        server.AddFile("/home/user/tool.bash", "#!/bin/bash\n", Executable);
        server.AddLink("/home/user/link.sh", "/home/user/mine.sh");
        server.AddFile("/etc/group", "user:x:1000:\nstaff:x:1000:user,other\n");
    });

    [Fact]
    public Task Run_is_offered_only_for_a_shell_script_and_greyed_for_several_rows() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Scripts();
        ServerPage page = await set.Explore();

        await set.Pick(page, "notes.txt");
        MenuItem[] items = await Menu(set, page);
        Assert.DoesNotContain(ServerFilesWords.Run, Names(items));
        Assert.DoesNotContain(ServerFilesWords.MakeExecutableAndRun, Names(items));
        Assert.DoesNotContain(ServerFilesWords.SetArguments, Names(items));

        await set.Pick(page, "docs");
        Assert.DoesNotContain(ServerFilesWords.Run, Names(await Menu(set, page)));

        await set.Pick(page, "mine.sh");
        items = await Menu(set, page);
        Assert.Equal([ServerFilesWords.Open, ServerFilesWords.Run, ServerFilesWords.SetArguments], Names(items).Take(3));
        Assert.True(Find(items, ServerFilesWords.Run).IsEnabled);
        Assert.True(Find(items, ServerFilesWords.SetArguments).IsEnabled);

        await set.Pick(page, "tool.bash");
        Assert.Contains(ServerFilesWords.Run, Names(await Menu(set, page)));

        await set.Pick(page, "mine.sh", "plain.sh");
        items = await Menu(set, page);
        MenuItem run = Items(items, ServerFilesWords.Run, ServerFilesWords.MakeExecutableAndRun).Single();
        Assert.False(run.IsEnabled);
        Assert.Equal(ServerFilesWords.OneRowOnly, ToolTip.GetTip(run));
        Assert.False(Find(items, ServerFilesWords.SetArguments).IsEnabled);

        await set.Pick(page, "mine.sh", "notes.txt");
        Assert.False(Items(await Menu(set, page), ServerFilesWords.Run, ServerFilesWords.MakeExecutableAndRun).Single().IsEnabled);
    });

    private static IEnumerable<MenuItem> Items(IEnumerable<MenuItem> items, params string[] names) =>
        items.Where(item => names.Contains(AutomationProperties.GetName(item)));

    [Fact]
    public Task Run_follows_this_logins_bits() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Scripts();
        ServerPage page = await set.Explore();

        async Task<string?> Offered(string name)
        {
            await set.Pick(page, name);
            return Items(await Menu(set, page), ServerFilesWords.Run, ServerFilesWords.MakeExecutableAndRun).SingleOrDefault() is { } item
                ? AutomationProperties.GetName(item) : null;
        }

        Assert.Equal(ServerFilesWords.Run, await Offered("mine.sh"));
        Assert.Equal(ServerFilesWords.MakeExecutableAndRun, await Offered("plain.sh"));
        Assert.Equal(ServerFilesWords.Run, await Offered("theirs.sh"));
        Assert.Equal(ServerFilesWords.Run, await Offered("others.sh"));
        // The owner class alone counts, and it has no read bit: the kernel refuses it, so Run is not offered.
        Assert.Equal(ServerFilesWords.MakeExecutableAndRun, await Offered("blocked.sh"));
        // This login is not in that file's group, and the others have no run bit.
        Assert.Equal(ServerFilesWords.MakeExecutableAndRun, await Offered("group-only.sh"));
    });

    [Fact]
    public Task Run_for_root_and_for_a_login_the_server_does_not_list_asks_for_any_run_bit() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Open(server =>
        {
            server.AddFile("/home/user/locked.sh", "x", 0x1C0, 2000, 2000);      // 0700 of another
            server.AddFile("/home/user/plain.sh", "x", Plain, 2000, 2000);
            server.AddFile("/etc/passwd", "user:x:1000:1000::/home/user:/bin/sh\nroot:x:0:0::/root:/bin/sh\n");
        });

        async Task<string?> Offered(Connection connection, string name)
        {
            ServerPage page = await set.Explore(connection);
            await set.Pick(page, name);
            return Items(await Menu(set, page), ServerFilesWords.Run, ServerFilesWords.MakeExecutableAndRun).SingleOrDefault() is { } item
                ? AutomationProperties.GetName(item) : null;
        }

        Connection root = new(Guid.NewGuid(), "root box", "root.example.test", 22, "root");
        Connection unknown = new(Guid.NewGuid(), "ghost box", "ghost.example.test", 22, "ghost");
        Assert.Equal(ServerFilesWords.Run, await Offered(root, "locked.sh"));
        Assert.Equal(ServerFilesWords.MakeExecutableAndRun, await Offered(root, "plain.sh"));
        Assert.Equal(ServerFilesWords.Run, await Offered(unknown, "locked.sh"));
        Assert.Equal(ServerFilesWords.MakeExecutableAndRun, await Offered(unknown, "plain.sh"));
    });

    [Fact]
    public Task Links_offer_neither_Run_nor_the_modes() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Scripts();
        ServerPage page = await set.Explore();
        await set.Pick(page, "link.sh");

        MenuItem[] items = await Menu(set, page);
        MenuItem run = Items(items, ServerFilesWords.Run, ServerFilesWords.MakeExecutableAndRun).Single();
        Assert.False(run.IsEnabled);
        Assert.Equal(ServerFilesWords.LinkNotRun, ToolTip.GetTip(run));
        Assert.False(Find(items, ServerFilesWords.SetArguments).IsEnabled);
        Assert.False(Find(items, ServerFilesWords.MakeExecutable).IsEnabled);
        Assert.DoesNotContain(ServerFilesWords.RemoveExecutable, Names(items));
        Click(run);
        Click(Find(items, ServerFilesWords.MakeExecutable));
        await set.Settle();
        Assert.Equal(0, set.Server.Count("mode"));
    });

    [Fact]
    public Task The_page_raises_Run_Make_Executable_and_Run_Set_Arguments_and_Terminal_with_the_connection() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Scripts();
        ServerPage page = await set.Explore();
        List<string> raised = [];
        set.Work.RunRequested += (connection, entry, make) => raised.Add($"run {connection.Id == set.Connection.Id} {entry.FullPath} {make}");
        set.Work.ArgumentsRequested += (connection, entry) => raised.Add($"args {connection.Id == set.Connection.Id} {entry.FullPath}");
        set.Work.TerminalRequested += (connection, folder) => raised.Add($"terminal {connection.Id == set.Connection.Id} {folder}");

        await set.Pick(page, "mine.sh");
        MenuItem[] items = await Menu(set, page);
        Click(Find(items, ServerFilesWords.Run));
        Click(Find(items, ServerFilesWords.SetArguments));
        await set.Pick(page, "plain.sh");
        Click(Find(await Menu(set, page), ServerFilesWords.MakeExecutableAndRun));

        set.Rig.Window.ShowTab(page);
        await Headless.Until(() => page.View.IsEffectivelyVisible && page.View.Bounds.Height > 0, "the page to show");
        Button terminal = page.View.GetVisualDescendants().OfType<Button>().First(button => ToolTip.GetTip(button) as string == ServerFilesWords.TerminalTip("web"));
        await set.Rig.Click(terminal);

        Assert.Equal(
            [
                "run True /home/user/mine.sh False",
                "args True /home/user/mine.sh",
                "run True /home/user/plain.sh True",
                "terminal True /home/user",
            ],
            raised);
        // The page only raises: no mode was set and no file was written by any of it.
        Assert.Equal(0, set.Server.Count("mode"));
    });

    [Fact]
    public Task The_terminal_asks_for_the_folder_the_page_shows_now() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Open();
        ServerPage page = await set.Explore();
        List<string> folders = [];
        set.Work.TerminalRequested += (_, folder) => folders.Add(folder);

        await set.Pick(page, "docs");
        await set.Rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => page.Folder == "/home/user/docs" && page.Entries.Any(entry => entry.Name == "readme.md"), "the folder");
        set.Rig.Window.ShowTab(page);
        await Headless.Until(() => page.View.IsEffectivelyVisible && page.View.Bounds.Height > 0, "the page to show");
        await set.Rig.Click(page.View.GetVisualDescendants().OfType<Button>().First(button => ToolTip.GetTip(button) as string == ServerFilesWords.TerminalTip("web")));

        Assert.Equal(["/home/user/docs"], folders);
    });

    [Fact]
    public Task Double_click_and_Enter_on_a_script_open_it_and_raise_nothing() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Scripts();
        ServerPage page = await set.Explore();
        int raised = 0;
        set.Work.RunRequested += (_, _, _) => raised++;
        set.Work.TerminalRequested += (_, _) => raised++;

        EditorTab tab = await set.Open(page, "mine.sh");
        await set.Settle();

        Assert.True(tab.IsRemote);
        Assert.Equal(0, raised);
        Assert.Equal(0, set.Server.Count("mode"));
    });

    // ---- what a run asks first, and a rename ----

    [Fact]
    public Task StatForRun_and_LoginOf_give_what_the_server_has_now() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Scripts();
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "plain.sh");

        Assert.Equal(Plain, (await set.Work.StatForRunAsync(tab))?.Mode);
        set.Server.AddFile("/home/user/plain.sh", "x", PrivateRun);
        Assert.Equal(PrivateRun, (await set.Work.StatForRunAsync(tab))?.Mode);

        LoginIds? login = await set.Work.LoginOf(set.Connection);
        Assert.Equal(1000u, login?.Uid);
        Assert.Contains(1000u, login!.Groups);
        Assert.Null(await set.Work.LoginOf(new Connection(Guid.NewGuid(), "ghost", "ghost.example.test", 22, "ghost")));
    });

    [Fact]
    public Task SaveForRun_is_true_only_for_a_saved_file_and_says_why_not() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Scripts();
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "mine.sh");

        Assert.True(await set.Work.SaveForRunAsync(tab));

        await Type(set, tab, "# one\n");
        Assert.True(tab.Dirty);
        Assert.True(await set.Work.SaveForRunAsync(tab));
        Assert.False(tab.Dirty);
        Assert.Contains("# one", set.Server.Text("/home/user/mine.sh"));

        // A save the server refuses runs nothing: the old file is not run.
        set.Server.NoPosixRename = true;
        set.Server.DenyWrite("/home/user/mine.sh");
        await Type(set, tab, "# two\n");
        Assert.False(await set.Work.SaveForRunAsync(tab));
        Assert.True(tab.Dirty);
        Assert.Contains("mine.sh", Said(set));
    });

    [Fact]
    public Task A_rename_or_a_move_raises_Moved_with_the_connection_and_both_paths() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Scripts();
        ServerPage page = await set.Explore();
        List<(Guid, string, string)> moved = [];
        set.Work.Moved += (id, from, to, _) => moved.Add((id, from, to));

        await set.Pick(page, "mine.sh");
        set.NameAnswer = "yours.sh";
        await set.Rig.Press(PhysicalKey.F2);
        await Headless.Until(() => moved.Count == 1, "the rename to be told");
        Assert.Equal((set.Connection.Id, "/home/user/mine.sh", "/home/user/yours.sh"), moved[0]);

        await set.Pick(page, "yours.sh");
        await set.Rig.Press(PhysicalKey.X, RawInputModifiers.Control);
        await set.Pick(page, "docs");
        await set.Rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => page.Folder == "/home/user/docs" && page.Entries.Any(entry => entry.Name == "readme.md"), "the folder");
        await set.Rig.Press(PhysicalKey.V, RawInputModifiers.Control);
        await Headless.Until(() => moved.Count == 2, "the move to be told");
        Assert.Equal((set.Connection.Id, "/home/user/yours.sh", "/home/user/docs/yours.sh"), moved[1]);
    });

    // ---- the pictures ----

    [Fact]
    public Task The_script_menu_and_the_header_in_light_and_Passenger_dark() => Headless.Run(async () =>
    {
        using ServerChangesTests.Setup set = Scripts();
        ServerPage page = await set.Explore();
        await set.Pick(page, "plain.sh");
        ContextMenu menu = ServerChangesTests.Setup.ListOf(page).ContextMenu!;
        foreach ((Avalonia.Styling.ThemeVariant variant, string name) in new[] { (Avalonia.Styling.ThemeVariant.Light, "server-script-menu-light"), (Avalonia.Styling.ThemeVariant.Dark, "server-script-menu-dark") })
        {
            set.Rig.Window.RequestedThemeVariant = variant;
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            await set.Rig.RightClick(ServerChangesTests.Setup.ListOf(page).Items.OfType<ListBoxItem>().First(item => item.IsSelected));
            try
            {
                await Headless.Until(() => menu.IsOpen, "the page's menu");
                await Headless.Pass(TimeSpan.FromMilliseconds(100));
                set.Rig.Shot(name);
                Assert.Equal(
                    [ServerFilesWords.Open, ServerFilesWords.MakeExecutableAndRun, ServerFilesWords.SetArguments, ServerFilesWords.NewFile, ServerFilesWords.NewFolder,
                        ServerFilesWords.UploadFiles, ServerFilesWords.UploadFolder, ServerFilesWords.DownloadItem, ServerFilesWords.Cut, ServerFilesWords.Paste,
                        ServerFilesWords.CopyPath, ServerFilesWords.CopyAsScp, ServerFilesWords.MakeExecutable, ServerFilesWords.RenameItem, ServerFilesWords.DeleteItem],
                    Names(menu.Items.OfType<MenuItem>()));
            }
            finally
            {
                await set.Rig.Press(PhysicalKey.Escape);
                await Headless.Pass(TimeSpan.FromMilliseconds(100));
            }
        }
    });
}
