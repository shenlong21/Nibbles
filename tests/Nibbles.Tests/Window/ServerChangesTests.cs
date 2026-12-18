using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Nibbles.App.ServerFiles;
using Nibbles.Core.Remote;
using Nibbles.Core.Transfers;
using Nibbles.Editor;
using Nibbles.Testing;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Changing files on a server from its page (R1 to R3, R8 to R10 of the changes ledger): a new file or folder, a
/// rename, a delete, Cut and Paste, a row dropped on a folder, the paths copied, all against <see cref="FakeServer"/>, which
/// counts every operation. No test here logs in to a real server.</summary>
public sealed class ServerChangesTests
{
    /// <summary>One window, its server and the connection to it; what the window asks is answered here, never in a dialog.</summary>
    internal sealed class Setup : IDisposable
    {
        private readonly string hostsFile = Path.Combine(Path.GetTempPath(), $"nibbles-known-{Guid.NewGuid():N}");

        private Setup(Rig rig, FakeServer server, Connection connection)
        {
            Rig = rig;
            Server = server;
            Connection = connection;
            Work.Links = server;
            Work.Hosts = new KnownHosts([hostsFile], []);
            Work.Reveal = _ => Task.FromResult("hunter2");
            Work.TrustAnswer = _ => Task.FromResult(true);
            Work.ChoiceAnswer = (_, _, answers) => Task.FromResult<string?>(answers.Contains(ServerFilesWords.DontSave) ? ServerFilesWords.DontSave : null);
            Rig.Window.NameAsker = (title, current) =>
            {
                Names.Add((title, current));
                return Task.FromResult(NameAnswer);
            };
            Rig.Window.DeleteAnswer = question =>
            {
                Questions.Add(question);
                DeletesWhenAsked?.Invoke();
                return Task.FromResult(Deletes);
            };
        }

        public Rig Rig { get; }

        public FakeServer Server { get; }

        public Connection Connection { get; }

        public string? NameAnswer { get; set; }

        public bool Deletes { get; set; } = true;

        public Action? DeletesWhenAsked { get; set; }

        public List<(string Title, string Current)> Names { get; } = [];

        public List<string> Questions { get; } = [];

        public ServerFilesController Work => Rig.Window.ServerWork;

        public static Setup Open(Action<FakeServer>? prepare = null)
        {
            FakeServer server = new();
            server.AddFile("/home/user/notes.txt", "one\ntwo\n");
            server.AddFile("/home/user/todo.md", "# todo\n");
            server.AddFolder("/home/user/docs");
            server.AddFile("/home/user/docs/readme.md", "# Readme\n");
            server.AddFolder("/home/user/docs/deep");
            server.AddFile("/home/user/docs/deep/x.txt", "x\n");
            server.AddFolder("/home/user/archive");
            server.AddFolder("/var/www");
            server.AddFile("/var/www/index.html", "<p>hi</p>\n");
            server.AddLink("/home/user/www", "/var/www");
            server.AddFile("/etc/passwd", "user:x:1000:1000:User:/home/user:/bin/bash\n");
            server.AddFile("/etc/group", "user:x:1000:\n");
            prepare?.Invoke(server);
            return new Setup(Rig.Empty(), server, new Connection(Guid.NewGuid(), "web", "example.test", 22, "user"));
        }

        public async Task<ServerPage> Explore(Connection? connection = null)
        {
            Connection which = connection ?? Connection;
            Work.Explore(which);
            ServerPage page = Work.Pages.Single(found => found.Connection == which);
            await Headless.Until(() => page.Entries.Any(), "the page to list");
            return page;
        }

        public static ListBox ListOf(ServerPage page) => page.View.GetVisualDescendants().OfType<ListBox>().First();

        private static ListBoxItem Row(ServerPage page, string name) =>
            ListOf(page).Items.OfType<ListBoxItem>().First(item => (item.Tag as RemoteEntry)?.Name == name);

        public async Task Pick(ServerPage page, params string[] names)
        {
            ListBox list = ListOf(page);
            await Headless.Until(() => names.All(name => list.Items.OfType<ListBoxItem>().Any(item => (item.Tag as RemoteEntry)?.Name == name)), "the rows");
            list.SelectedItems!.Clear();
            foreach (string name in names)
            {
                list.SelectedItems.Add(Row(page, name));
            }
            list.ContainerFromItem(Row(page, names[0]))?.Focus();
            await Headless.Pass(TimeSpan.FromMilliseconds(30));
        }

        /// <summary>A moment for something that must not happen to not happen; what is to happen is waited for with
        /// <see cref="Headless.Until"/>.</summary>
        public async Task Settle() => await Headless.Pass(TimeSpan.FromMilliseconds(150));

        public async Task<MenuItem> Item(ServerPage page, string name)
        {
            ContextMenu menu = ListOf(page).ContextMenu!;
            ListBoxItem first = ListOf(page).Items.OfType<ListBoxItem>().First(item => item.IsSelected);
            await Rig.RightClick(first);
            await Headless.Pass(TimeSpan.FromMilliseconds(60));
            menu.Close();
            return menu.Items.OfType<MenuItem>().First(item => AutomationProperties.GetName(item) == name);
        }

        public static void Click(MenuItem item) => item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

        public async Task<EditorTab> Open(ServerPage page, string name)
        {
            await Pick(page, name);
            await Rig.Press(PhysicalKey.Enter);
            await Headless.Until(() => Work.Files.Any(tab => tab.Name == name), $"{name} to open");
            EditorTab tab = Work.Files.First(found => found.Name == name);
            await Headless.Until(() => tab.Editor.Bounds.Height > 0, "the editor to show");
            return tab;
        }

        public IReadOnlyList<string> Copies => [.. Rig.Window.PasteWork.History.Items.Select(copied => copied.Text)];

        public void Dispose()
        {
            Rig.Dispose();
            File.Delete(hostsFile);
        }
    }

    private static string? Said(Setup set) => set.Rig.Window.GetVisualDescendants().OfType<StatusBar>().First().Said;

    private static string[] Names(ServerPage page) => [.. page.Entries.Select(entry => entry.Name)];

    // ---- R1: new ----

    [Fact]
    public Task New_file_and_folder_from_the_menu_and_the_bar_are_made_in_the_folder_shown_and_the_file_opens_remote() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();

        set.NameAnswer = "fresh.txt";
        Setup.Click(await set.Item(page, ServerFilesWords.NewFile));
        await Headless.Until(() => set.Work.Files.Any(tab => tab.Name == "fresh.txt"), "the new file to open");

        EditorTab tab = set.Work.Files.Single();
        Assert.True(tab.IsRemote);
        Assert.Equal("sftp://user@example.test/home/user/fresh.txt", tab.Path);
        Assert.True(set.Server.Exists("/home/user/fresh.txt"));
        Assert.Empty(set.Server.Bytes("/home/user/fresh.txt"));
        Assert.Equal(("New File", string.Empty), set.Names.Last());

        set.NameAnswer = "made";
        set.Rig.Window.ShowTab(page);
        await Headless.Until(() => page.View.IsEffectivelyVisible && page.View.Bounds.Height > 0, "the page to show");
        Button bar = page.View.GetVisualDescendants().OfType<Button>().First(button => ToolTip.GetTip(button) as string == ServerFilesWords.NewFolderTip);
        await set.Rig.Click(bar);
        await Headless.Until(() => set.Server.Exists("/home/user/made"), "the new folder");
        await Headless.Until(() => Names(page).Contains("made"), "the page to list it");

        Assert.Equal(("New Folder", string.Empty), set.Names.Last());
        Assert.Equal(["made"], page.ChosenNames);
        Assert.Equal("/home/user", page.Folder);
    });

    [Fact]
    public Task A_taken_or_invalid_name_is_refused_and_nothing_is_overwritten() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        byte[] before = set.Server.Bytes("/home/user/notes.txt");
        int writes = set.Server.Writes;

        set.NameAnswer = "notes.txt";
        Setup.Click(await set.Item(page, ServerFilesWords.NewFile));
        await Headless.Until(() => Said(set)?.Contains(ServerFilesWords.NameTaken("notes.txt"), StringComparison.Ordinal) == true, "the refusal");

        Assert.Equal(before, set.Server.Bytes("/home/user/notes.txt"));
        Assert.Equal(writes, set.Server.Writes);
        Assert.Contains(ServerFilesWords.NameTaken("notes.txt"), Said(set));
        Assert.Empty(set.Work.Files);

        set.NameAnswer = "docs";
        Setup.Click(await set.Item(page, ServerFilesWords.NewFolder));
        await Headless.Until(() => Said(set)?.Contains(ServerFilesWords.NameTaken("docs"), StringComparison.Ordinal) == true, "the refusal");

        int made = set.Server.Count("create") + set.Server.Count("mkdir");
        set.NameAnswer = "a/b";
        Setup.Click(await set.Item(page, ServerFilesWords.NewFile));
        await Headless.Until(() => Said(set) == RemotePath.CheckName("a/b"), "the refusal");
        Assert.Equal(made, set.Server.Count("create") + set.Server.Count("mkdir"));
    });

    // ---- R2: rename ----

    [Fact]
    public Task F2_renames_on_the_server_and_a_taken_name_is_refused() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        await set.Pick(page, "todo.md");
        set.NameAnswer = "done.md";

        await set.Rig.Press(PhysicalKey.F2);
        await Headless.Until(() => Names(page).Contains("done.md"), "the renamed row");

        Assert.Equal(("Rename", "todo.md"), set.Names.Last());
        Assert.False(set.Server.Exists("/home/user/todo.md"));
        Assert.Equal("# todo\n", set.Server.Text("/home/user/done.md"));
        Assert.Equal(["done.md"], page.ChosenNames);

        await set.Pick(page, "notes.txt");
        set.NameAnswer = "done.md";
        await set.Rig.Press(PhysicalKey.F2);
        await Headless.Until(() => Said(set)?.Contains(ServerFilesWords.NameTaken("done.md"), StringComparison.Ordinal) == true, "the refusal");

        Assert.Contains(ServerFilesWords.NameTaken("done.md"), Said(set));
        Assert.Equal("# todo\n", set.Server.Text("/home/user/done.md"));
        Assert.True(set.Server.Exists("/home/user/notes.txt"));
    });

    [Fact]
    public Task A_renamed_open_file_keeps_its_tab_and_edits_and_saves_to_the_new_name() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "notes.txt");
        tab.Editor.Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(30));
        await set.Rig.Type("typed ");
        string text = tab.Editor.Text;
        Assert.True(tab.Dirty);
        set.Rig.Window.ShowTab(page);
        await set.Pick(page, "notes.txt");
        set.NameAnswer = "notes.json";

        await set.Rig.Press(PhysicalKey.F2);
        await Headless.Until(() => tab.Name == "notes.json", "the tab to follow");

        Assert.Equal("sftp://user@example.test/home/user/notes.json", tab.Path);
        Assert.Equal(text, tab.Editor.Text);
        Assert.True(tab.Dirty);
        Assert.Equal("/home/user/notes.json", set.Work.RemotePathOf(tab));

        await set.Work.SaveAsync(tab);

        Assert.Equal(text, set.Server.Text("/home/user/notes.json"));
        Assert.False(set.Server.Exists("/home/user/notes.txt"));
    });

    [Fact]
    public Task A_renamed_folder_takes_its_open_files_with_it() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        await set.Pick(page, "docs");
        await set.Rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => page.Folder == "/home/user/docs" && Names(page).Contains("readme.md"), "docs");
        EditorTab tab = await set.Open(page, "readme.md");
        set.Rig.Window.ShowTab(page);
        await set.Pick(page, "readme.md");
        await set.Rig.Press(PhysicalKey.Backspace);
        await Headless.Until(() => page.Folder == "/home/user" && Names(page).Contains("notes.txt"), "the folder above");
        await set.Pick(page, "docs");
        set.NameAnswer = "manual";

        await set.Rig.Press(PhysicalKey.F2);
        await Headless.Until(() => tab.Path == "sftp://user@example.test/home/user/manual/readme.md", "the tab under the folder to follow");

        Assert.Equal("/home/user/manual/readme.md", set.Work.RemotePathOf(tab));
        Assert.Equal("readme.md", tab.Name);
        Assert.True(set.Server.Exists("/home/user/manual/deep/x.txt"));
    });

    [Fact]
    public Task A_file_being_saved_refuses_a_rename() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "notes.txt");
        tab.Editor.Focus();
        await set.Rig.Type("x");
        set.Rig.Window.ShowTab(page);
        await set.Pick(page, "notes.txt");
        set.NameAnswer = "other.txt";
        // The server file changed since it was opened, so the save asks, and the question holds the save open.
        set.Server.Change("/home/user/notes.txt", "changed elsewhere\n");
        TaskCompletionSource<string?> gate = new();
        set.Work.ChoiceAnswer = (_, _, _) => gate.Task;

        Task saving = set.Work.SaveAsync(tab);
        await Headless.Until(() => set.Work.Saving(tab), "the save to begin");
        await set.Rig.Press(PhysicalKey.F2);
        await Headless.Until(() => Said(set) == ServerFilesWords.BeingSaved("notes.txt"), "the refusal");

        Assert.Equal(ServerFilesWords.BeingSaved("notes.txt"), Said(set));
        Assert.Equal(0, set.Server.Count("rename"));
        gate.SetResult(ServerFilesWords.Overwrite);
        await saving;
        Assert.True(set.Server.Exists("/home/user/notes.txt"));
        Assert.False(set.Server.Exists("/home/user/other.txt"));
        Assert.Equal("notes.txt", tab.Name);
    });

    [Fact]
    public Task A_file_being_saved_refuses_a_delete() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "notes.txt");
        tab.Editor.Focus();
        await set.Rig.Type("x");
        set.Rig.Window.ShowTab(page);
        await set.Pick(page, "notes.txt");
        set.Server.Change("/home/user/notes.txt", "changed elsewhere\n");
        TaskCompletionSource<string?> gate = new();
        set.Work.ChoiceAnswer = (_, _, _) => gate.Task;

        Task saving = set.Work.SaveAsync(tab);
        try
        {
            await Headless.Until(() => set.Work.Saving(tab), "the save to begin");
            await set.Rig.Press(PhysicalKey.Delete);
            await Headless.Until(() => Said(set) == ServerFilesWords.BeingSaved("notes.txt"), "the refusal");
            Assert.Empty(set.Questions);
        }
        finally
        {
            gate.SetResult(ServerFilesWords.Overwrite);
            await saving;
        }
        Assert.True(set.Server.Exists("/home/user/notes.txt"));
    });

    [Fact]
    public Task A_save_that_begins_while_a_rename_waits_its_turn_refuses_the_rename_when_it_runs() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "notes.txt");
        tab.Editor.Focus();
        await set.Rig.Type("x");
        set.Rig.Window.ShowTab(page);
        await set.Pick(page, "notes.txt");
        set.NameAnswer = "other.txt";

        // A listing holds the session, so the rename's step waits behind it; the save begins after the rename was asked.
        set.Server.HoldListing();
        Task saving;
        try
        {
            await set.Rig.Press(PhysicalKey.F5);
            await Headless.Until(() => set.Server.ListingWaiting, "the listing to wait");
            await set.Rig.Press(PhysicalKey.F2);
            await Headless.Until(() => set.Names.Count > 0, "the rename to be asked");
            Assert.False(set.Work.Saving(tab));
            saving = set.Work.SaveAsync(tab);
            Assert.True(set.Work.Saving(tab));
        }
        finally
        {
            set.Server.ReleaseListing();
        }

        await Headless.Until(() => saving.IsCompleted, "the save to end");
        Assert.Equal(0, set.Server.Count("rename"));
        Assert.True(set.Server.Exists("/home/user/notes.txt"));
        Assert.False(set.Server.Exists("/home/user/other.txt"));
        Assert.Equal("notes.txt", tab.Name);
    });

    // ---- R3: delete ----

    [Fact]
    public Task Delete_asks_naming_what_goes_and_that_it_cannot_be_undone() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        await set.Pick(page, "notes.txt");

        set.Deletes = false;
        await set.Rig.Press(PhysicalKey.Delete);
        await Headless.Until(() => set.Questions.Count > 0, "the question");

        Assert.Equal([ServerFilesWords.DeleteQuestion(page.Entries.First(entry => entry.Name == "notes.txt"), null)], set.Questions);
        Assert.Contains("notes.txt", set.Questions[0]);
        Assert.Contains("cannot be undone", set.Questions[0]);
        Assert.True(set.Server.Exists("/home/user/notes.txt"));
        Assert.Equal(0, set.Server.Count("delete"));

        set.Deletes = true;
        Setup.Click(await set.Item(page, ServerFilesWords.DeleteItem));
        await Headless.Until(() => !set.Server.Exists("/home/user/notes.txt"), "the file to go");
        await Headless.Until(() => !Names(page).Contains("notes.txt"), "the page to list again");
    });

    [Fact]
    public Task A_folder_is_counted_first_and_nothing_is_deleted_before_the_answer() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        await set.Pick(page, "docs");
        int deletesWhenAsked = -1;
        int listsWhenAsked = 0;
        set.DeletesWhenAsked = () =>
        {
            deletesWhenAsked = set.Server.Count("delete") + set.Server.Count("rmdir");
            listsWhenAsked = set.Server.Count("list");
        };

        await set.Rig.Press(PhysicalKey.Delete);
        await Headless.Until(() => !set.Server.Exists("/home/user/docs"), "the folder to go");

        Assert.Equal(0, deletesWhenAsked);
        Assert.True(listsWhenAsked >= 3, "the folder, and the folder in it, were listed to be counted");
        Assert.Equal("Delete docs and the 2 files and 1 folder in it? This cannot be undone.", set.Questions.Single());
        Assert.False(set.Server.Exists("/home/user/docs/deep/x.txt"));
    });

    [Fact]
    public Task A_link_to_a_folder_is_deleted_as_a_link_and_its_target_stays() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        await set.Pick(page, "www");

        await set.Rig.Press(PhysicalKey.Delete);
        await Headless.Until(() => !set.Server.Exists("/home/user/www"), "the link to go");

        Assert.Contains("link", set.Questions.Single());
        Assert.True(set.Server.Exists("/var/www/index.html"));
        Assert.True(set.Server.Exists("/var/www"));
        Assert.Equal(0, set.Server.Count("rmdir"));
    });

    [Fact]
    public Task A_deleted_open_file_keeps_its_tab_and_text_marked_gone() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "notes.txt");
        string text = tab.Editor.Text;
        set.Rig.Window.ShowTab(page);
        await set.Pick(page, "notes.txt");

        await set.Rig.Press(PhysicalKey.Delete);
        await Headless.Until(() => tab.Problem is not null, "the tab to be marked");

        Assert.Equal(ServerFilesWords.Gone("notes.txt", "user@example.test"), tab.Problem);
        Assert.Equal(text, tab.Editor.Text);
        Assert.Contains(tab, set.Rig.Window.OpenTabs);
        Assert.Equal([ServerFilesWords.Close], set.Work.Choices(tab).Select(choice => choice.Label));
        await set.Work.SaveAsync(tab);
        Assert.False(set.Server.Exists("/home/user/notes.txt"));
    });

    [Fact]
    public Task Backspace_still_goes_up_and_Delete_deletes() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        await set.Pick(page, "docs");
        await set.Rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => page.Folder == "/home/user/docs" && Names(page).Contains("readme.md"), "docs");
        await set.Pick(page, "readme.md");

        await set.Rig.Press(PhysicalKey.Backspace);
        await Headless.Until(() => page.Folder == "/home/user" && Names(page).Contains("notes.txt"), "the folder above");

        Assert.Empty(set.Questions);
        Assert.True(set.Server.Exists("/home/user/docs/readme.md"));
    });

    // ---- R8: copy path ----

    [Fact]
    public Task Copy_Path_takes_every_chosen_row_one_a_line() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        await set.Pick(page, "notes.txt", "todo.md");

        Setup.Click(await set.Item(page, ServerFilesWords.CopyPath));
        await Headless.Until(() => set.Copies.Count > 0, "the copy");

        Assert.Equal("/home/user/notes.txt\n/home/user/todo.md", set.Copies.First());
    });

    [Fact]
    public Task Copy_as_user_at_host_path() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        await set.Pick(page, "notes.txt", "docs");

        Setup.Click(await set.Item(page, ServerFilesWords.CopyAsScp));
        await Headless.Until(() => set.Copies.Count > 0, "the copy");

        Assert.Equal("user@example.test:/home/user/docs\nuser@example.test:/home/user/notes.txt", set.Copies.First());
    });

    // ---- R9: after a change ----

    [Fact]
    public Task After_each_change_the_page_lists_again_keeping_the_chosen_rows() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        await set.Pick(page, "notes.txt", "todo.md");
        int listings = set.Server.Count("list");
        set.Server.AddFile("/home/user/zzz.txt", "z");

        set.NameAnswer = "extra";
        Setup.Click(await set.Item(page, ServerFilesWords.NewFolder));
        await Headless.Until(() => Names(page).Contains("extra") && Names(page).Contains("zzz.txt"), "the page to list again");

        Assert.True(set.Server.Count("list") > listings);
        Assert.Equal(["extra"], page.ChosenNames);

        await set.Pick(page, "notes.txt", "todo.md");
        ListBoxItem listed = Setup.ListOf(page).Items.OfType<ListBoxItem>().First();
        await set.Rig.Press(PhysicalKey.F5);
        await Headless.Until(() => !ReferenceEquals(Setup.ListOf(page).Items.OfType<ListBoxItem>().FirstOrDefault(), listed), "the page to list again");
        Assert.Equal(["notes.txt", "todo.md"], page.ChosenNames.Order(StringComparer.Ordinal).ToArray());
    });

    [Fact]
    public Task A_refused_change_says_the_servers_words_and_leaves_the_page() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server => server.Unwritable("/home/user"));
        ServerPage page = await set.Explore();
        await set.Pick(page, "notes.txt");
        string[] names = Names(page);
        int listings = set.Server.Count("list");
        set.NameAnswer = "renamed.txt";

        await set.Rig.Press(PhysicalKey.F2);
        await Headless.Until(() => Said(set)?.Contains(FakeServer.DeniedWords, StringComparison.Ordinal) == true, "the refusal");

        Assert.Contains(FakeServer.DeniedWords, Said(set));
        Assert.Equal(names, Names(page));
        Assert.Equal(["notes.txt"], page.ChosenNames);
        Assert.Equal(listings, set.Server.Count("list"));
        Assert.True(set.Server.Exists("/home/user/notes.txt"));
    });

    // ---- R10: move ----

    [Fact]
    public Task Cut_and_Paste_moves_by_rename_on_one_server() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "notes.txt");
        set.Rig.Window.ShowTab(page);
        await set.Pick(page, "notes.txt", "todo.md");

        await set.Rig.Press(PhysicalKey.X, RawInputModifiers.Control);
        await set.Pick(page, "archive");
        await set.Rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => page.Folder == "/home/user/archive", "the folder");
        await set.Rig.Press(PhysicalKey.V, RawInputModifiers.Control);
        await Headless.Until(() => set.Server.Exists("/home/user/archive/notes.txt"), "the move");

        Assert.True(set.Server.Exists("/home/user/archive/todo.md"));
        Assert.False(set.Server.Exists("/home/user/notes.txt"));
        Assert.Equal(2, set.Server.Count("rename"));
        Assert.Equal(0, set.Server.Writes);
        await Headless.Until(() => Names(page).Contains("notes.txt"), "the page to list the moved files");
        Assert.Equal("sftp://user@example.test/home/user/archive/notes.txt", tab.Path);
    });

    [Fact]
    public Task A_row_dragged_onto_a_folder_row_moves_there() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        await set.Pick(page, "todo.md");
        ListBox list = Setup.ListOf(page);
        ListBoxItem target = list.Items.OfType<ListBoxItem>().First(item => (item.Tag as RemoteEntry)?.Name == "archive");
        Avalonia.Point at = target.TranslatePoint(new Avalonia.Point(target.Bounds.Width / 2, target.Bounds.Height / 2), set.Rig.Window)!.Value;
        DataTransfer data = new();
        data.Add(DataTransferItem.Create(DragAndDrop.Format, new DragItems([], new ServerDrag(set.Connection.Id, [page.Entries.First(entry => entry.Name == "todo.md")]))));

        set.Rig.Window.DragDrop(at, RawDragEventType.DragOver, data, DragDropEffects.Move, RawInputModifiers.None);
        Assert.Contains(StyleClasses.DropTarget, target.Classes);
        set.Rig.Window.DragDrop(at, RawDragEventType.Drop, data, DragDropEffects.Move, RawInputModifiers.None);
        await Headless.Until(() => set.Server.Exists("/home/user/archive/todo.md"), "the move");

        Assert.False(set.Server.Exists("/home/user/todo.md"));
        Assert.DoesNotContain(StyleClasses.DropTarget, target.Classes);
    });

    [Fact]
    public Task Paste_goes_into_the_open_folder_even_with_a_folder_row_chosen() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();

        // Cut here, pasted in another folder: it lands in the folder shown.
        await set.Pick(page, "todo.md");
        await set.Rig.Press(PhysicalKey.X, RawInputModifiers.Control);
        await set.Pick(page, "archive");
        await set.Rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => page.Folder == "/home/user/archive", "the folder");
        await set.Rig.Press(PhysicalKey.V, RawInputModifiers.Control);
        await Headless.Until(() => set.Server.Exists("/home/user/archive/todo.md"), "the move into the folder shown");

        // With a folder row chosen the paste still goes into the folder shown, never into that row's folder (A5).
        await set.Pick(page, "todo.md");
        await set.Rig.Press(PhysicalKey.X, RawInputModifiers.Control);
        await set.Rig.Press(PhysicalKey.Backspace);
        await Headless.Until(() => page.Folder == "/home/user" && Names(page).Contains("docs"), "the folder above");
        await set.Pick(page, "docs");
        await set.Rig.Press(PhysicalKey.V, RawInputModifiers.Control);
        await Headless.Until(() => set.Server.Exists("/home/user/todo.md"), "the move into the folder shown");
        Assert.False(set.Server.Exists("/home/user/docs/todo.md"));
        Assert.Equal("/home/user", page.Folder);
    });

    [Fact]
    public Task A_move_clash_asks() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server =>
        {
            server.AddFile("/home/user/archive/notes.txt", "old\n");
            server.AddFile("/home/user/archive/todo.md", "old todo\n");
        });
        List<Clash> asked = [];
        ServerPage page = await set.Explore();
        set.Work.ClashAnswer = clash =>
        {
            asked.Add(clash);
            return Task.FromResult(new ClashAnswer(clash.Name == "notes.txt" ? ClashChoice.Replace : ClashChoice.Skip));
        };
        await set.Pick(page, "notes.txt", "todo.md");
        await set.Rig.Press(PhysicalKey.X, RawInputModifiers.Control);
        await set.Pick(page, "archive");
        await set.Rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => page.Folder == "/home/user/archive", "the folder");

        await set.Rig.Press(PhysicalKey.V, RawInputModifiers.Control);
        await Headless.Until(() => asked.Count == 2, "both to be asked");
        await Headless.Until(() => set.Server.Exists("/home/user/archive/notes.txt") && !set.Server.Exists("/home/user/notes.txt"), "the moves");

        Assert.Equal(["notes.txt", "todo.md"], asked.Select(clash => clash.Name).ToArray());
        Assert.Equal("one\ntwo\n", set.Server.Text("/home/user/archive/notes.txt"));
        Assert.Equal("old todo\n", set.Server.Text("/home/user/archive/todo.md"));
        Assert.True(set.Server.Exists("/home/user/todo.md"));
        Assert.False(set.Server.Exists("/home/user/notes.txt"));
    });

    [Fact]
    public Task Do_this_for_the_rest_holds_for_the_rows_after_it() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server =>
        {
            server.AddFile("/home/user/archive/notes.txt", "old\n");
            server.AddFile("/home/user/archive/todo.md", "old todo\n");
        });
        int asks = 0;
        ServerPage page = await set.Explore();
        set.Work.ClashAnswer = _ =>
        {
            asks++;
            return Task.FromResult(new ClashAnswer(ClashChoice.Skip, ForRest: true));
        };
        await set.Pick(page, "notes.txt", "todo.md");
        await set.Rig.Press(PhysicalKey.X, RawInputModifiers.Control);
        await set.Pick(page, "archive");
        await set.Rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => page.Folder == "/home/user/archive", "the folder");

        await set.Rig.Press(PhysicalKey.V, RawInputModifiers.Control);
        await Headless.Until(() => asks > 0, "the clash to be asked");
        // That nothing more is asked or moved is a check of what did not happen: it is given a moment to.
        await set.Settle();

        Assert.Equal(1, asks);
        Assert.Equal("old\n", set.Server.Text("/home/user/archive/notes.txt"));
        Assert.Equal("old todo\n", set.Server.Text("/home/user/archive/todo.md"));
    });

    [Fact]
    public Task Copy_within_the_server_and_another_servers_paste_are_not_offered() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        await set.Pick(page, "notes.txt");

        Assert.DoesNotContain(Setup.ListOf(page).ContextMenu!.Items.OfType<MenuItem>().Select(AutomationProperties.GetName), name => name == "Copy");
        MenuItem paste = await set.Item(page, ServerFilesWords.Paste);
        Assert.False(paste.IsEnabled);
        Assert.Equal(ServerFilesWords.NothingCut, ToolTip.GetTip(paste));

        await set.Rig.Press(PhysicalKey.C, RawInputModifiers.Control);
        await set.Rig.Press(PhysicalKey.V, RawInputModifiers.Control);
        // Nothing is to happen, which is given a moment to not happen.
        await set.Settle();
        Assert.Equal(0, set.Server.Count("rename"));

        await set.Rig.Press(PhysicalKey.X, RawInputModifiers.Control);
        Assert.True((await set.Item(page, ServerFilesWords.Paste)).IsEnabled);
        Connection other = new(Guid.NewGuid(), "other", "other.test", 22, "user");
        ServerPage elsewhere = await set.Explore(other);
        MenuItem there = await set.Item(elsewhere, ServerFilesWords.Paste);
        Assert.False(there.IsEnabled);
        Assert.Equal(ServerFilesWords.CutElsewhere, ToolTip.GetTip(there));
    });

    [Fact]
    public Task A_folder_cannot_go_into_itself() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        await set.Pick(page, "docs");
        await set.Rig.Press(PhysicalKey.X, RawInputModifiers.Control);
        await set.Rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => page.Folder == "/home/user/docs" && Names(page).Contains("deep"), "docs");

        await set.Rig.Press(PhysicalKey.V, RawInputModifiers.Control);
        await Headless.Until(() => Said(set)?.Contains("cannot be moved into itself", StringComparison.Ordinal) == true, "the refusal");

        Assert.Contains("cannot be moved into itself", Said(set));
        Assert.Equal(0, set.Server.Count("rename"));
        Assert.True(set.Server.Exists("/home/user/docs/readme.md"));

        // Dropped on its own row, or on one under it, a folder is not taken.
        ListBox list = Setup.ListOf(page);
        ListBoxItem deep = list.Items.OfType<ListBoxItem>().First(item => (item.Tag as RemoteEntry)?.Name == "deep");
        Avalonia.Point at = deep.TranslatePoint(new Avalonia.Point(deep.Bounds.Width / 2, deep.Bounds.Height / 2), set.Rig.Window)!.Value;
        RemoteEntry docs = new("docs", "/home/user/docs", RemoteKind.Folder, 0x1ED, 1000, 1000, 0, DateTimeOffset.Now);
        DataTransfer data = new();
        data.Add(DataTransferItem.Create(DragAndDrop.Format, new DragItems([], new ServerDrag(set.Connection.Id, [docs]))));
        set.Rig.Window.DragDrop(at, RawDragEventType.DragOver, data, DragDropEffects.Move, RawInputModifiers.None);
        Assert.DoesNotContain(StyleClasses.DropTarget, deep.Classes);
        set.Rig.Window.DragDrop(at, RawDragEventType.Drop, data, DragDropEffects.Move, RawInputModifiers.None);
        // A drop that is not taken does nothing, which is given a moment to not happen.
        await set.Settle();
        Assert.Equal(0, set.Server.Count("rename"));
    });

    [Fact]
    public Task The_pages_menu_in_light_and_dark() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        await set.Pick(page, "notes.txt");
        await set.Rig.Press(PhysicalKey.X, RawInputModifiers.Control);
        ContextMenu menu = Setup.ListOf(page).ContextMenu!;
        // As ContextMenuTests shoots its menus: the theme is set before the menu opens (a popup is outside the styled
        // tree), and each menu is closed with Escape before the next. Switching the theme under an open menu hung the run.
        foreach ((Avalonia.Styling.ThemeVariant variant, string name) in new[] { (Avalonia.Styling.ThemeVariant.Light, "server-page-menu-light"), (Avalonia.Styling.ThemeVariant.Dark, "server-page-menu-dark") })
        {
            set.Rig.Window.RequestedThemeVariant = variant;
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            await set.Rig.RightClick(Setup.ListOf(page).Items.OfType<ListBoxItem>().First(item => item.IsSelected));
            try
            {
                await Headless.Until(() => menu.IsOpen, "the page's menu");
                await Headless.Pass(TimeSpan.FromMilliseconds(100));
                set.Rig.Shot(name);
                Assert.Equal(
                    [ServerFilesWords.Open, ServerFilesWords.NewFile, ServerFilesWords.NewFolder, ServerFilesWords.UploadFiles, ServerFilesWords.UploadFolder,
                        ServerFilesWords.DownloadItem, ServerFilesWords.Cut, ServerFilesWords.Paste,
                        ServerFilesWords.CopyPath, ServerFilesWords.CopyAsScp, ServerFilesWords.MakeExecutable, ServerFilesWords.RenameItem, ServerFilesWords.DeleteItem],
                    menu.Items.OfType<MenuItem>().Select(item => AutomationProperties.GetName(item)).OfType<string>().ToArray());
            }
            finally
            {
                await set.Rig.Press(PhysicalKey.Escape);
                await Headless.Pass(TimeSpan.FromMilliseconds(100));
            }
        }
    });
}
