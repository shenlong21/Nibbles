using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Nibbles.App.Crashes;
using Nibbles.App.Explorer;
using Nibbles.App.ServerFiles;
using Nibbles.App.Shell;
using Nibbles.Core.Remote;
using Nibbles.Core.Transfers;
using Nibbles.Editor;
using Nibbles.Testing;
using Nibbles.Ui;
using Passenger.Core;
using Xunit;
using Setup = Nibbles.Tests.Window.ServerChangesTests.Setup;

namespace Nibbles.Tests.Window;

/// <summary>Uploading to a server and downloading from it (R4 to R7 of the changes ledger), against <see cref="FakeServer"/>:
/// files dropped on the page or chosen through the picker, rows dropped on the Explorer, what a clash asks, and what the
/// status bar and the page say while it runs and at the end. Headless has no system drag, so a drop is raised on the window as
/// the shared drop target hears it; a drag begun by hand is the owner's to check.</summary>
public sealed class ServerTransferTests
{
    private const int ThreePieces = 600_000;

    /// <summary>A folder of this computer's files to upload from, or to download into, taken away at the end.</summary>
    private sealed class Scratch : IDisposable
    {
        public string Folder { get; } = Directory.CreateTempSubdirectory("nibbles-transfer-").FullName;

        public string File(string relative, string text) => File(relative, System.Text.Encoding.UTF8.GetBytes(text));

        public string File(string relative, byte[] bytes)
        {
            string path = Path.Combine(Folder, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            System.IO.File.WriteAllBytes(path, bytes);
            return path;
        }

        public string Dir(string relative, params (string Name, string Text)[] files)
        {
            string path = Path.Combine(Folder, relative);
            Directory.CreateDirectory(path);
            foreach ((string name, string text) in files)
            {
                File(Path.Combine(relative, name), text);
            }
            return path;
        }

        public void Dispose() => Directory.Delete(Folder, recursive: true);
    }

    private static byte[] Pattern(int length) => [.. Enumerable.Range(0, length).Select(at => (byte)(at % 251))];

    private static string? Said(Setup set) => set.Rig.Window.GetVisualDescendants().OfType<StatusBar>().First().Said;

    private static StatusItem JobItem(Setup set) => set.Rig.Window.GetVisualDescendants().OfType<StatusItem>().First(item => item.Name == "serverJob");

    private static ListBoxItem RowOf(ServerPage page, string name) =>
        Setup.ListOf(page).Items.OfType<ListBoxItem>().First(item => (item.Tag as RemoteEntry)?.Name == name);

    private static Point Middle(Setup set, Control control) =>
        control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), set.Rig.Window)!.Value;

    /// <summary>Empty room at the foot of a list, where no row is.</summary>
    private static Point Room(Setup set, Control list) =>
        list.TranslatePoint(new Point(list.Bounds.Width / 2, list.Bounds.Height - 6), set.Rig.Window)!.Value;

    private static DataTransfer Dragged(params string[] paths)
    {
        DataTransfer data = new();
        data.Add(DataTransferItem.Create(DragAndDrop.Format, new DragItems(paths)));
        return data;
    }

    private static DataTransfer DraggedRows(Setup set, ServerPage page, params string[] names)
    {
        DataTransfer data = new();
        data.Add(DataTransferItem.Create(DragAndDrop.Format, new DragItems([], new ServerDrag(set.Connection.Id, [.. page.Entries.Where(entry => names.Contains(entry.Name))]))));
        return data;
    }

    private static void Drop(Setup set, Point at, DataTransfer data)
    {
        set.Rig.Window.DragDrop(at, RawDragEventType.DragOver, data, DragDropEffects.Copy, RawInputModifiers.None);
        set.Rig.Window.DragDrop(at, RawDragEventType.Drop, data, DragDropEffects.Copy, RawInputModifiers.None);
    }

    private static async Task Ended(Setup set) => await Headless.Until(() => set.Work.Jobs == 0, "the transfer to end");

    private static bool NoTemporaries(FakeServer server, string folder) => !server.Names(folder).Any(name => name.Contains(".nibbles-", StringComparison.Ordinal));

    private static TreeViewItem ExplorerRow(Setup set, string name) => set.Rig.Window.GetVisualDescendants().OfType<TreeViewItem>()
        .First(row => row.IsEffectivelyVisible && (row.DataContext as ExplorerNode)?.Name == name);

    /// <summary>Answers each clash from the list in turn and counts what was asked.</summary>
    private static Func<Clash, Task<ClashAnswer>> Answers(List<string> asked, params ClashAnswer[] answers)
    {
        int at = 0;
        return clash =>
        {
            asked.Add(clash.Name);
            return Task.FromResult(answers[Math.Min(at++, answers.Length - 1)]);
        };
    }

    // ---- R4: upload ----

    [Fact]
    public Task Explorer_rows_dropped_on_the_page_upload_into_the_folder_shown() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        using Scratch local = new();
        string file = local.File("a.txt", "alpha\n");
        string folder = local.Dir("pics", ("one.txt", "1"));
        local.File(Path.Combine("pics", "deep", "two.txt"), "2");
        ServerPage page = await set.Explore();

        Drop(set, Room(set, Setup.ListOf(page)), Dragged(file, folder));
        await Ended(set);

        Assert.Equal("alpha\n", set.Server.Text("/home/user/a.txt"));
        Assert.Equal("1", set.Server.Text("/home/user/pics/one.txt"));
        Assert.Equal("2", set.Server.Text("/home/user/pics/deep/two.txt"));
        Assert.True(NoTemporaries(set.Server, "/home/user"));
        await Headless.Until(() => page.Entries.Any(entry => entry.Name == "a.txt") && page.Entries.Any(entry => entry.Name == "pics"), "the page to list what came");
        Assert.Equal(1, set.Server.Logins);
    });

    [Fact]
    public Task Files_dropped_on_a_folder_row_go_into_it() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        using Scratch local = new();
        string file = local.File("b.txt", "beta\n");
        ServerPage page = await set.Explore();
        ListBoxItem target = RowOf(page, "archive");
        Point at = Middle(set, target);
        DataTransfer data = Dragged(file);

        set.Rig.Window.DragDrop(at, RawDragEventType.DragOver, data, DragDropEffects.Copy, RawInputModifiers.None);
        Assert.Contains(StyleClasses.DropTarget, target.Classes);
        set.Rig.Window.DragDrop(at, RawDragEventType.Drop, data, DragDropEffects.Copy, RawInputModifiers.None);
        await Ended(set);

        Assert.Equal("beta\n", set.Server.Text("/home/user/archive/b.txt"));
        Assert.False(set.Server.Exists("/home/user/b.txt"));
        Assert.DoesNotContain(StyleClasses.DropTarget, target.Classes);
    });

    [Fact]
    public Task Files_dragged_over_a_file_row_mark_no_row_and_go_to_the_folder_shown() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        using Scratch local = new();
        string file = local.File("c.txt", "gamma\n");
        ServerPage page = await set.Explore();
        ListBoxItem notes = RowOf(page, "notes.txt");
        ListBoxItem folder = RowOf(page, "archive");
        DataTransfer data = Dragged(file);

        set.Rig.Window.DragDrop(Middle(set, notes), RawDragEventType.DragOver, data, DragDropEffects.Copy, RawInputModifiers.None);
        Assert.DoesNotContain(page.View.GetVisualDescendants().OfType<ListBoxItem>(), row => row.Classes.Contains(StyleClasses.DropTarget));
        set.Rig.Window.DragDrop(Middle(set, folder), RawDragEventType.DragOver, data, DragDropEffects.Copy, RawInputModifiers.None);
        Assert.Contains(StyleClasses.DropTarget, folder.Classes);
        set.Rig.Window.DragDrop(Middle(set, notes), RawDragEventType.DragOver, data, DragDropEffects.Copy, RawInputModifiers.None);
        Assert.DoesNotContain(StyleClasses.DropTarget, folder.Classes);
        set.Rig.Window.DragDrop(Middle(set, notes), RawDragEventType.Drop, data, DragDropEffects.Copy, RawInputModifiers.None);
        await Ended(set);

        Assert.Equal("gamma\n", set.Server.Text("/home/user/c.txt"));
    });

    [Fact]
    public Task System_files_dropped_on_the_page_upload() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        using Scratch local = new();
        string file = local.File("from-the-desktop.txt", "gift\n");
        ServerPage page = await set.Explore();
        Avalonia.Platform.Storage.IStorageFile? stored = await set.Rig.Window.StorageProvider.TryGetFileFromPathAsync(new Uri(file));
        Assert.NotNull(stored);
        DataTransfer data = new();
        data.Add(DataTransferItem.CreateFile(stored));

        Drop(set, Room(set, Setup.ListOf(page)), data);
        await Ended(set);

        Assert.Equal("gift\n", set.Server.Text("/home/user/from-the-desktop.txt"));
    });

    [Fact]
    public Task Upload_Files_and_Upload_Folder_use_the_picker_from_the_menu_and_the_bar() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        using Scratch local = new();
        string one = local.File("one.txt", "1");
        string two = local.File("two.txt", "2");
        string folder = local.Dir("tree", ("leaf.txt", "leaf"));
        ServerPage page = await set.Explore();
        await set.Pick(page, "notes.txt");

        set.Work.FilesPicked = () => Task.FromResult<IReadOnlyList<string>>([one, two]);
        Setup.Click(await set.Item(page, ServerFilesWords.UploadFiles));
        await Ended(set);
        Assert.Equal("1", set.Server.Text("/home/user/one.txt"));
        Assert.Equal("2", set.Server.Text("/home/user/two.txt"));

        set.Work.FolderPicked = () => Task.FromResult<string?>(folder);
        Setup.Click(await set.Item(page, ServerFilesWords.UploadFolder));
        await Ended(set);
        Assert.Equal("leaf", set.Server.Text("/home/user/tree/leaf.txt"));

        // The bar's button asks the same, and uploads into the folder the page shows.
        string three = local.File("three.txt", "3");
        set.Work.FilesPicked = () => Task.FromResult<IReadOnlyList<string>>([three]);
        Button bar = page.View.GetVisualDescendants().OfType<Button>().First(button => Avalonia.Controls.ToolTip.GetTip(button) as string == ServerFilesWords.UploadTip);
        bar.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Headless.Until(() => Said(set)?.StartsWith("Uploaded 1 file", StringComparison.Ordinal) == true && set.Work.Jobs == 0, "the bar's upload");

        // Giving up in the picker uploads nothing.
        set.Work.FilesPicked = () => Task.FromResult<IReadOnlyList<string>>([]);
        bar.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await set.Settle();
        Assert.Equal(0, set.Work.Jobs);
    });

    [Fact]
    public Task A_stopped_upload_leaves_no_half_file() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        using Scratch local = new();
        string big = local.File("big.bin", Pattern(ThreePieces));
        ServerPage page = await set.Explore();

        set.Server.HoldPiece();
        try
        {
            Drop(set, Room(set, Setup.ListOf(page)), Dragged(big));
            await Headless.Until(() => set.Server.PieceWaiting, "the first piece to wait");
            Assert.Contains(".nibbles-", string.Join(' ', set.Server.Names("/home/user")));

            JobItem(set).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Ended(set);
        }
        finally
        {
            set.Server.ReleasePiece();
        }

        Assert.False(set.Server.Exists("/home/user/big.bin"));
        Assert.True(NoTemporaries(set.Server, "/home/user"));
        Assert.StartsWith("Stopped after", Said(set));
        Assert.False(JobItem(set).IsVisible);
    });

    // ---- R5: download ----

    [Fact]
    public Task Page_rows_dropped_on_the_Explorer_download_there() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        Directory.CreateDirectory(set.Rig.PathOf("sub"));
        File.WriteAllText(set.Rig.PathOf("plain.txt"), "plain\n");
        ((Nibbles.App.SourceControl.ISourceControlHost)set.Rig.Window).Refresh();
        await Headless.Until(() => set.Rig.Window.GetVisualDescendants().OfType<TreeViewItem>().Count(row => (row.DataContext as ExplorerNode)?.Name is "sub" or "plain.txt" && row.Bounds.Height > 0) == 2, "the folder and the file in the tree");
        TreeViewItem sub = ExplorerRow(set, "sub");
        Point at = Middle(set, sub);
        DataTransfer data = DraggedRows(set, page, "notes.txt", "docs");

        set.Rig.Window.DragDrop(at, RawDragEventType.DragOver, data, DragDropEffects.Copy, RawInputModifiers.None);
        Assert.Contains(StyleClasses.DropTarget, sub.Classes);
        set.Rig.Window.DragDrop(at, RawDragEventType.Drop, data, DragDropEffects.Copy, RawInputModifiers.None);
        await Ended(set);

        Assert.Equal("one\ntwo\n", File.ReadAllText(set.Rig.PathOf(Path.Combine("sub", "notes.txt"))));
        Assert.Equal("x\n", File.ReadAllText(set.Rig.PathOf(Path.Combine("sub", "docs", "deep", "x.txt"))));
        Assert.DoesNotContain(StyleClasses.DropTarget, sub.Classes);

        // Over a file's row the drop goes to its folder, so the file's row is not marked.
        TreeViewItem file = ExplorerRow(set, "plain.txt");
        set.Rig.Window.DragDrop(Middle(set, file), RawDragEventType.DragOver, data, DragDropEffects.Copy, RawInputModifiers.None);
        Assert.DoesNotContain(StyleClasses.DropTarget, file.Classes);
        Assert.DoesNotContain(StyleClasses.DropTarget, sub.Classes);

        // Empty room in the tree is the open folder; a drag that is not a page's is not taken at all.
        TreeView tree = set.Rig.Find<TreeView>()!;
        Drop(set, Room(set, tree), DraggedRows(set, page, "todo.md"));
        await Ended(set);
        Assert.Equal("# todo\n", File.ReadAllText(set.Rig.PathOf("todo.md")));
        Point over = Middle(set, sub);
        set.Rig.Window.DragDrop(over, RawDragEventType.DragOver, Dragged("/nowhere"), DragDropEffects.Copy, RawInputModifiers.None);
        Assert.DoesNotContain(StyleClasses.DropTarget, sub.Classes);
    });

    [Fact]
    public Task Download_asks_a_folder() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        using Scratch local = new();
        ServerPage page = await set.Explore();
        await set.Pick(page, "notes.txt", "docs");

        set.Work.FolderPicked = () => Task.FromResult<string?>(local.Folder);
        Setup.Click(await set.Item(page, ServerFilesWords.DownloadItem));
        await Ended(set);

        Assert.Equal("one\ntwo\n", File.ReadAllText(Path.Combine(local.Folder, "notes.txt")));
        Assert.Equal("# Readme\n", File.ReadAllText(Path.Combine(local.Folder, "docs", "readme.md")));
        Assert.Equal("x\n", File.ReadAllText(Path.Combine(local.Folder, "docs", "deep", "x.txt")));
        Assert.StartsWith("Downloaded 3 files", Said(set));

        // Nothing chosen, nothing to download: the item is greyed and says why.
        await set.Pick(page, "notes.txt");
        Assert.True((await set.Item(page, ServerFilesWords.DownloadItem)).IsEnabled);
    });

    [Fact]
    public Task A_stopped_download_leaves_no_half_file() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server => server.AddFile("/home/user/big.bin", Pattern(ThreePieces)));
        using Scratch local = new();
        ServerPage page = await set.Explore();
        await set.Pick(page, "big.bin");
        set.Work.FolderPicked = () => Task.FromResult<string?>(local.Folder);

        set.Server.HoldPiece();
        try
        {
            Setup.Click(await set.Item(page, ServerFilesWords.DownloadItem));
            await Headless.Until(() => set.Server.PieceWaiting, "the first piece to wait");
            JobItem(set).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Ended(set);
        }
        finally
        {
            set.Server.ReleasePiece();
        }

        Assert.Empty(Directory.GetFileSystemEntries(local.Folder));
        Assert.StartsWith("Stopped after", Said(set));
    });

    // ---- R6: clashes ----

    [Fact]
    public Task A_clash_asks_Replace_Skip_Cancel_and_for_the_rest_both_ways() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server =>
        {
            server.AddFile("/home/user/a.txt", "old a");
            server.AddFile("/home/user/b.txt", "old b");
            server.AddFile("/home/user/c.txt", "old c");
        });
        using Scratch local = new();
        string[] paths = [local.File("a.txt", "new a"), local.File("b.txt", "new b"), local.File("c.txt", "new c")];
        ServerPage page = await set.Explore();
        List<string> asked = [];

        // Replace this one only; Skip, for the rest: the third is not asked.
        set.Work.ClashAnswer = Answers(asked, new ClashAnswer(ClashChoice.Replace), new ClashAnswer(ClashChoice.Skip, ForRest: true));
        Drop(set, Room(set, Setup.ListOf(page)), Dragged(paths));
        await Ended(set);
        Assert.Equal(["a.txt", "b.txt"], asked);
        Assert.Equal("new a", set.Server.Text("/home/user/a.txt"));
        Assert.Equal("old b", set.Server.Text("/home/user/b.txt"));
        Assert.Equal("old c", set.Server.Text("/home/user/c.txt"));
        Assert.Contains("2 skipped", Said(set));
        Assert.True(NoTemporaries(set.Server, "/home/user"));

        // Cancel: nothing after it is done.
        asked.Clear();
        set.Work.ClashAnswer = Answers(asked, new ClashAnswer(ClashChoice.Cancel));
        Drop(set, Room(set, Setup.ListOf(page)), Dragged(paths[1], paths[2]));
        await Ended(set);
        Assert.Equal(["b.txt"], asked);
        Assert.Equal("old b", set.Server.Text("/home/user/b.txt"));
        Assert.StartsWith("Stopped after", Said(set));

        // The other way: a download asks the same, Replace for the rest replaces every one.
        using Scratch there = new();
        there.File("a.txt", "mine a");
        there.File("b.txt", "mine b");
        asked.Clear();
        await set.Pick(page, "a.txt", "b.txt", "c.txt");
        set.Work.FolderPicked = () => Task.FromResult<string?>(there.Folder);
        set.Work.ClashAnswer = Answers(asked, new ClashAnswer(ClashChoice.Replace, ForRest: true));
        Setup.Click(await set.Item(page, ServerFilesWords.DownloadItem));
        await Ended(set);
        Assert.Equal(["a.txt"], asked);
        Assert.Equal("new a", File.ReadAllText(Path.Combine(there.Folder, "a.txt")));
        Assert.Equal("old b", File.ReadAllText(Path.Combine(there.Folder, "b.txt")));
        Assert.Equal("old c", File.ReadAllText(Path.Combine(there.Folder, "c.txt")));
        Assert.Empty(Directory.GetFiles(there.Folder, "*.tmp*"));
    });

    [Fact]
    public Task A_folder_there_already_is_merged_and_each_file_asked() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        using Scratch local = new();
        string docs = local.Dir("docs", ("readme.md", "NEW readme"), ("added.txt", "added"));
        local.File(Path.Combine("docs", "deep", "x.txt"), "NEW x");
        ServerPage page = await set.Explore();
        List<string> asked = [];
        // The readme is replaced and the file in the folder below it is not: each is asked on its own.
        set.Work.ClashAnswer = clash =>
        {
            asked.Add(clash.Name);
            return Task.FromResult(new ClashAnswer(clash.Name == "readme.md" ? ClashChoice.Replace : ClashChoice.Skip));
        };

        Drop(set, Room(set, Setup.ListOf(page)), Dragged(docs));
        await Ended(set);

        Assert.Equal(["readme.md", "x.txt"], asked.Order(StringComparer.Ordinal).ToArray());
        Assert.Equal("added", set.Server.Text("/home/user/docs/added.txt"));
        Assert.Equal("NEW readme", set.Server.Text("/home/user/docs/readme.md"));
        Assert.Equal("x\n", set.Server.Text("/home/user/docs/deep/x.txt"));
        Assert.True(NoTemporaries(set.Server, "/home/user/docs"));
    });

    [Fact]
    public Task Replace_on_upload_keeps_the_files_mode_by_the_swap() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server => server.AddFile("/home/user/run.sh", "old\n", mode: 0x1ED));
        using Scratch local = new();
        string file = local.File("run.sh", "new\n");
        ServerPage page = await set.Explore();
        long before = set.Server.Inode("/home/user/run.sh");
        set.Work.ClashAnswer = Answers([], new ClashAnswer(ClashChoice.Replace));

        Drop(set, Room(set, Setup.ListOf(page)), Dragged(file));
        await Ended(set);

        Assert.Equal("new\n", set.Server.Text("/home/user/run.sh"));
        Assert.Equal(0x1ED, set.Server.ModeOf("/home/user/run.sh"));
        Assert.NotEqual(before, set.Server.Inode("/home/user/run.sh"));
        Assert.True(NoTemporaries(set.Server, "/home/user"));
    });

    [Fact]
    public Task A_replace_that_cannot_swap_fails_saying_why_and_leaves_the_file() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server =>
        {
            server.AddFile("/home/user/run.sh", "old\n");
            server.NoPosixRename = true;
        });
        using Scratch local = new();
        string file = local.File("run.sh", "new\n");
        ServerPage page = await set.Explore();
        set.Work.ClashAnswer = Answers([], new ClashAnswer(ClashChoice.Replace));

        Drop(set, Room(set, Setup.ListOf(page)), Dragged(file));
        await Ended(set);

        Assert.Equal("old\n", set.Server.Text("/home/user/run.sh"));
        Assert.Contains("is not replaced", page.Notice);
        Assert.True(NoTemporaries(set.Server, "/home/user"));
    });

    [Fact]
    public Task The_clash_dialog_asks_Replace_Skip_Cancel_with_the_rest_box_unticked() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server => server.AddFile("/home/user/a.txt", "old a"));
        using Scratch local = new();
        string file = local.File("a.txt", "new a, longer");
        ServerPage page = await set.Explore();

        foreach ((ThemeVariant variant, string name) in new[] { (ThemeVariant.Light, "server-clash-light"), (ThemeVariant.Dark, "server-clash-dark") })
        {
            set.Rig.Window.RequestedThemeVariant = variant;
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            Drop(set, Room(set, Setup.ListOf(page)), Dragged(file));
            try
            {
                await Headless.Until(() => set.Rig.Window.OwnedWindows.Count == 1, "the clash question");
                Avalonia.Controls.Window ask = set.Rig.Window.OwnedWindows[0];
                ask.RequestedThemeVariant = variant;
                await Headless.Pass(TimeSpan.FromMilliseconds(150));

                Assert.Equal([ServerFilesWords.Replace, ServerFilesWords.Skip, "Cancel"], ask.GetVisualDescendants().OfType<Button>().Where(button => button is not CheckBox).Select(button => button.Content).OfType<string>().ToArray());
                Assert.False(ask.GetVisualDescendants().OfType<CheckBox>().Single(box => Equals(box.Content, "Do this for the rest")).IsChecked);
                Assert.Contains("Replace it with the one from this computer", ask.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).First(text => text?.Contains("already", StringComparison.Ordinal) == true));
                Rig.Shot(ask, name);

                Button skip = ask.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, ServerFilesWords.Skip));
                Point at = skip.TranslatePoint(new Point(skip.Bounds.Width / 2, skip.Bounds.Height / 2), ask)!.Value;
                ask.MouseMove(at);
                ask.MouseDown(at, MouseButton.Left);
                ask.MouseUp(at, MouseButton.Left);
                await Ended(set);
            }
            finally
            {
                foreach (Avalonia.Controls.Window open in set.Rig.Window.OwnedWindows.ToList())
                {
                    open.Close();
                }
            }
            Assert.Equal("old a", set.Server.Text("/home/user/a.txt"));
        }
    });

    // ---- R7: progress, never held, one session, the end ----

    [Fact]
    public Task A_transfer_shows_files_and_bytes_in_the_status_bar_and_a_click_stops_it() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        using Scratch local = new();
        string big = local.File("big.bin", Pattern(ThreePieces));
        ServerPage page = await set.Explore();
        StatusItem job = JobItem(set);
        Assert.False(job.IsVisible);
        set.Rig.Window.RequestedThemeVariant = ThemeVariant.Dark;

        set.Server.HoldPiece();
        try
        {
            Drop(set, Room(set, Setup.ListOf(page)), Dragged(big));
            await Headless.Until(() => set.Server.PieceWaiting && job.IsVisible && job.Working, "the first piece, and the status");
            await Headless.Until(() => job.Text?.StartsWith("Uploading 0 of 1 file", StringComparison.Ordinal) == true, "the files in the status bar");
            Assert.EndsWith("— user@example.test", job.Text);

            int pieces = set.Server.Pieces;
            set.Server.ReleasePiece();
            set.Server.HoldPiece();
            await Headless.Until(() => set.Server.Pieces == pieces + 1 && set.Server.PieceWaiting, "the second piece");
            await Headless.Until(() => job.Text!.Contains("256.0 of 585.9 KB", StringComparison.Ordinal), "the bytes done in the status bar");
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            set.Rig.Shot("server-transfer-status");

            // The palette's command stops it as the click does.
            AppAction stop = set.Rig.Window.Commands.Single(action => action.Name == ServerFilesWords.StopTransfer);
            Assert.True(stop.Can());
            stop.Run();
            await Ended(set);
        }
        finally
        {
            set.Server.ReleasePiece();
        }

        Assert.False(job.IsVisible);
        Assert.False(job.Working);
        Assert.False(set.Rig.Window.Commands.Single(action => action.Name == ServerFilesWords.StopTransfer).Can());
    });

    [Fact]
    public Task The_page_lists_and_a_file_saves_while_a_transfer_runs() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        using Scratch local = new();
        string big = local.File("big.bin", Pattern(4_000_000));
        ServerPage page = await set.Explore();
        EditorTab tab = await set.Open(page, "notes.txt");
        tab.Editor.Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(30));
        await set.Rig.Type("typed ");
        set.Rig.Window.ShowTab(page);
        await set.Settle();
        string typed = tab.Editor.Text;

        set.Server.HoldPiece();
        try
        {
            Drop(set, Room(set, Setup.ListOf(page)), Dragged(big));
            await Headless.Until(() => set.Server.PieceWaiting, "a piece to be held");
            int listings = set.Server.Listings;

            set.Work.RefreshFront();
            Task saving = set.Work.SaveAsync(tab);
            // The window is not held: it goes on drawing and answering while the piece is.
            await Headless.Pass(TimeSpan.FromMilliseconds(150));
            Assert.Equal(listings, set.Server.Listings);
            Assert.Equal(1, set.Work.Jobs);

            // One piece lets a waiting step in; the next piece waits again. The listing and the save get their turns between pieces.
            for (int turn = 0; turn < 60 && !(saving.IsCompleted && set.Server.Listings > listings); turn++)
            {
                int pieces = set.Server.Pieces;
                set.Server.ReleasePiece();
                set.Server.HoldPiece();
                await Headless.Until(() => set.Server.Pieces > pieces && set.Server.PieceWaiting || saving.IsCompleted && set.Server.Listings > listings, "the next piece");
            }
            Assert.True(saving.IsCompleted, "the save went through between the pieces");
            Assert.True(set.Server.Listings > listings, "the page listed between the pieces");
            Assert.Equal(typed, set.Server.Text("/home/user/notes.txt"));
            Assert.Equal(1, set.Work.Jobs);
            Assert.False(set.Server.Exists("/home/user/big.bin"));
        }
        finally
        {
            set.Work.StopAll();
            set.Server.ReleasePiece();
        }
        await Ended(set);
    });

    [Fact]
    public Task A_transfer_makes_no_new_login() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        using Scratch local = new();
        string file = local.File("a.txt", "alpha\n");
        ServerPage page = await set.Explore();
        Assert.Equal(1, set.Server.Logins);

        Drop(set, Room(set, Setup.ListOf(page)), Dragged(file));
        await Ended(set);
        await set.Pick(page, "a.txt");
        set.Work.FolderPicked = () => Task.FromResult<string?>(local.Folder);
        set.Work.ClashAnswer = Answers([], new ClashAnswer(ClashChoice.Replace));
        Setup.Click(await set.Item(page, ServerFilesWords.DownloadItem));
        await Ended(set);

        Assert.Equal(1, set.Server.Logins);
        Assert.Equal(1, set.Server.Authentications);
        Assert.Equal(1, set.Work.Sessions);
    });

    [Fact]
    public Task The_end_says_copied_skipped_failed_and_the_banner_names_the_failure() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server =>
        {
            server.AddFile("/home/user/there.txt", "old");
            server.ReadBackDiffers(path => path.Contains(".bad.txt.nibbles-", StringComparison.Ordinal));
        });
        using Scratch local = new();
        string[] paths = [local.File("good.txt", "good"), local.File("there.txt", "new"), local.File("bad.txt", "bad")];
        ServerPage page = await set.Explore();
        set.Work.ClashAnswer = Answers([], new ClashAnswer(ClashChoice.Skip));

        Drop(set, Room(set, Setup.ListOf(page)), Dragged(paths));
        await Ended(set);

        Assert.Equal("Uploaded 1 file to /home/user on user@example.test: 1 skipped, 1 failed.", Said(set));
        Assert.Equal("good", set.Server.Text("/home/user/good.txt"));
        Assert.Equal("old", set.Server.Text("/home/user/there.txt"));
        Assert.False(set.Server.Exists("/home/user/bad.txt"));
        Assert.True(NoTemporaries(set.Server, "/home/user"));
        Assert.StartsWith("bad.txt was not copied", page.Notice);

        // Show All lists them in a dialog the person reads; Dismiss takes the banner away.
        Button dismiss = page.View.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, ServerFilesWords.Dismiss));
        Assert.Contains(page.View.GetVisualDescendants().OfType<Button>(), button => Equals(button.Content, ServerFilesWords.ShowAll));
        dismiss.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Null(page.Notice);
    });

    // ---- the review's fixes ----

    [Fact]
    public Task A_server_folder_that_cannot_be_read_while_planning_still_ends_with_the_summary() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server =>
        {
            server.AddFolder("/home/user/logs");
            server.AddFile("/home/user/logs/a.log", "fine");
            server.AddFolder("/home/user/logs/secret");
            server.DenyRead("/home/user/logs/secret");
        });
        using Scratch local = new();
        ServerPage page = await set.Explore();

        set.Work.Download(new ServerDrag(set.Connection.Id, [.. page.Entries.Where(entry => entry.Name == "logs")]), local.Folder);
        await Ended(set);

        Assert.Equal("Downloaded 1 file to " + local.Folder + " from user@example.test: 1 failed.", Said(set));
        Assert.Equal("fine", File.ReadAllText(Path.Combine(local.Folder, "logs", "a.log")));
        Assert.StartsWith("secret was not copied", page.Notice);
        Assert.False(JobItem(set).IsVisible);
    });

    [Fact]
    public Task A_job_that_faults_does_not_jam_the_one_behind_it() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server => server.Crash("/home/user/crash.txt"));
        using Scratch local = new();
        string crash = local.File("crash.txt", "x");
        string fine = local.File("fine.txt", "fine");
        ServerPage page = await set.Explore();
        List<Exception> reported = [];
        UnawaitedWork.Install((error, _) => reported.Add(error));
        try
        {
            set.Work.Upload(set.Connection, [crash], "/home/user");
            set.Work.Upload(set.Connection, [fine], "/home/user");
            await Ended(set);
            await Headless.Until(() => Said(set) is { } said && said.StartsWith("Uploaded 1 file", StringComparison.Ordinal), "the second job's end words");
        }
        finally
        {
            UnawaitedWork.Install((error, at) => CrashHandler.Record(at, error, endsProcess: false));
        }

        Assert.Equal("fine", set.Server.Text("/home/user/fine.txt"));
        Assert.Single(reported);
        Assert.False(JobItem(set).IsVisible);
        Assert.False(set.Work.Transferring);
        Assert.NotNull(page);
    });

    [Fact]
    public Task Counting_a_folder_shows_the_status_item_and_a_click_stops_it_deleting_nothing() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        ServerPage page = await set.Explore();
        await set.Pick(page, "docs");

        set.Server.HoldListing();
        try
        {
            await set.Rig.Press(PhysicalKey.Delete);
            await Headless.Until(() => set.Server.ListingWaiting, "the count to wait");
            Assert.True(JobItem(set).IsVisible);
            Assert.Equal(ServerFilesWords.Counting("docs"), JobItem(set).Text);
            Assert.True(set.Work.CanStop);

            JobItem(set).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Headless.Until(() => !JobItem(set).IsVisible, "the status item to go");
        }
        finally
        {
            set.Server.ReleaseListing();
        }

        Assert.Equal(ServerFilesWords.CountStopped("docs"), Said(set));
        Assert.Empty(set.Questions);
        Assert.True(set.Server.Exists("/home/user/docs/deep/x.txt"));
        Assert.False(set.Work.CanStop);
    });

    [Fact]
    public Task Stopping_a_delete_says_how_much_was_deleted_and_the_page_lists_again() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open(server => server.AddFolder("/home/user/aaa"));
        ServerPage page = await set.Explore();
        await set.Pick(page, "aaa", "docs");
        string[] all = ["/home/user/aaa", "/home/user/docs/deep/x.txt", "/home/user/docs/deep", "/home/user/docs/readme.md", "/home/user/docs"];

        // The count passes; the delete then waits at its third listing, having removed what came before.
        set.DeletesWhenAsked = () => set.Server.HoldListing(after: 2);
        try
        {
            await set.Rig.Press(PhysicalKey.Delete);
            await Headless.Until(() => set.Server.ListingWaiting, "the delete to wait");
            Assert.StartsWith("Deleting ", JobItem(set).Text, StringComparison.Ordinal);

            JobItem(set).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Headless.Until(() => !JobItem(set).IsVisible, "the status item to go");
        }
        finally
        {
            set.Server.ReleaseListing();
        }

        int gone = all.Count(path => !set.Server.Exists(path));
        Assert.InRange(gone, 1, all.Length - 1);
        await Headless.Until(() => Said(set) == ServerFilesWords.DeleteStopped(gone), "the stopped words");
        await Headless.Until(() => page.Entries.Select(entry => entry.Name).Order().SequenceEqual(set.Server.Names("/home/user").Order()), "the page to list again");
        Assert.Single(set.Questions);
    });

    [Fact]
    public Task Stop_and_Close_waits_for_the_stopped_transfer_to_take_its_temporary_file_away() => Headless.Run(async () =>
    {
        using Setup set = Setup.Open();
        using Scratch local = new();
        string big = local.File("big.bin", Pattern(ThreePieces));
        ServerPage page = await set.Explore();

        set.Server.HoldPiece();
        try
        {
            Drop(set, Room(set, Setup.ListOf(page)), Dragged(big));
            await Headless.Until(() => set.Server.PieceWaiting, "the first piece to wait");
            Assert.Contains(".nibbles-", string.Join(' ', set.Server.Names("/home/user")));
            Assert.True(set.Work.Transferring);

            Task stopping = set.Work.StopAllAndWaitAsync(TimeSpan.FromSeconds(30));
            Assert.False(set.Work.Transferring);
            await Headless.Until(() => stopping.IsCompleted, "the stop to end");
        }
        finally
        {
            set.Server.ReleasePiece();
        }

        // What the window closes on: nothing is left running, and nothing is left on the server.
        Assert.Equal(0, set.Work.Jobs);
        Assert.True(NoTemporaries(set.Server, "/home/user"));
        Assert.False(set.Server.Exists("/home/user/big.bin"));
    });
}
