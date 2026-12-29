using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Explorer;
using Nibbles.App.Preferences;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The Explorer choosing the row of the file whose tab comes to the front, and the setting that turns it off.</summary>
public sealed class ExplorerFollowTests
{
    [Fact]
    public Task A_file_opened_is_chosen_with_its_folders_open_and_in_view_while_the_editor_keeps_the_keys() => Headless.Run(async () =>
    {
        using Rig rig = await Filled();

        rig.Window.OpenFile(rig.PathOf("zzz.txt"));
        await Headless.Until(() => Chosen(rig) == rig.PathOf("zzz.txt") && InView(rig, "zzz.txt"), "the last file chosen and in view");
        Assert.True(rig.Editor.IsKeyboardFocusWithin);
        // Choosing it by code opened nothing but the file that was asked for.
        Assert.Equal("z\n", rig.Text);

        rig.Window.OpenFile(Deep(rig));
        await Headless.Until(() => Chosen(rig) == Deep(rig) && InView(rig, "b.txt"), "the nested file chosen and in view");
        Assert.True(rig.Editor.IsKeyboardFocusWithin);
        rig.Shot("explorer-follows");
    });

    [Fact]
    public Task A_file_far_down_a_folder_that_slides_open_is_brought_into_view() => Headless.Run(async () =>
    {
        // Time stands still: the folder's slide never ends by itself.
        using HeldClock clock = new();
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Directory.CreateDirectory(rig.PathOf("folder"));
        for (int i = 0; i < 90; i++)
        {
            File.WriteAllText(rig.PathOf(Path.Combine("folder", $"f{i:00}.txt")), "1\n");
        }
        await Headless.Until(() => Row(rig, "folder") is not null, "the folder to be listed");
        rig.Window.OpenFile(rig.PathOf(Path.Combine("folder", "f85.txt")));
        await Headless.Until(() => InView(rig, "f85.txt"), "the file's row in view");
    });

    [Theory]
    [InlineData("")]
    [InlineData("sub")]
    public Task A_chosen_row_keeps_the_choice_and_the_keys_as_files_come_and_go_beside_it(string folder) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        string In(string name) => rig.PathOf(Path.Combine(folder, name));
        Directory.CreateDirectory(rig.PathOf(folder));
        File.WriteAllText(In("m.txt"), "m\n");
        File.WriteAllText(In("gone.txt"), "g\n");
        await Headless.Until(() => Row(rig, folder.Length > 0 ? folder : "gone.txt") is not null, "the new files in the tree");
        rig.Window.OpenFile(In("m.txt"));
        await Headless.Until(() => Chosen(rig) == In("m.txt") && InView(rig, "m.txt") && Row(rig, "gone.txt") is not null, "the file chosen");
        // The editor takes the keys a moment after its file opens; they are given to the row after that.
        await Headless.Until(() => rig.Editor.IsKeyboardFocusWithin, "the editor to have the keys");
        await BookmarkTests.ChooseRow(rig, "m.txt");

        File.WriteAllText(In("b.txt"), "b\n");
        File.WriteAllText(In("z.txt"), "z\n");
        File.Delete(In("gone.txt"));
        await Headless.Until(() => Row(rig, "b.txt") is not null && Row(rig, "z.txt") is not null && Row(rig, "gone.txt") is null, "the tree to be read again");

        Assert.Equal(In("m.txt"), Chosen(rig));
        Assert.True(Row(rig, "m.txt")!.IsKeyboardFocusWithin);
        TreeView tree = rig.Find<TreeView>()!;
        List<string> names = [.. tree.GetVisualDescendants().OfType<TreeViewItem>().Select(row => ((ExplorerNode)row.DataContext!).Name)
            .Where(name => name is "b.txt" or "m.txt" or "z.txt")];
        Assert.Equal(["b.txt", "m.txt", "z.txt"], names);

        // F2 goes to it.
        string? asked = null;
        rig.Window.NameAsker = (_, current) =>
        {
            asked = current;
            return Task.FromResult<string?>(null);
        };
        await rig.Press(PhysicalKey.F2);
        Assert.Equal("m.txt", asked);
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task A_chosen_row_whose_folder_goes_away_is_let_go_and_a_new_item_goes_in_the_open_folder(bool newFolder) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Directory.CreateDirectory(rig.PathOf("dir"));
        File.WriteAllText(rig.PathOf(Path.Combine("dir", "in.txt")), "in\n");
        await Headless.Until(() => Row(rig, "dir") is not null, "the folder to be listed");
        rig.Window.OpenFile(rig.PathOf(Path.Combine("dir", "in.txt")));
        await Headless.Until(() => Chosen(rig) == rig.PathOf(Path.Combine("dir", "in.txt")), "the file in the folder chosen");

        Directory.Delete(rig.PathOf("dir"), true);
        await Headless.Until(() => Row(rig, "dir") is null, "the folder gone from the tree");
        TreeView tree = rig.Find<TreeView>()!;
        Assert.Null(tree.SelectedItem);
        Assert.Empty(tree.SelectedItems);

        rig.Window.NameAsker = (_, _) => Task.FromResult<string?>("new");
        await FromMenu(rig, newFolder ? "New Folder…" : "New File…");
        await Headless.Until(() => Path.Exists(rig.PathOf("new")), "the new item in the open folder");
        Assert.Equal(newFolder, Directory.Exists(rig.PathOf("new")));
        Assert.False(Directory.Exists(rig.PathOf("dir")));
    });

    [Fact]
    public Task Of_several_chosen_rows_only_those_that_went_away_are_let_go() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Directory.CreateDirectory(rig.PathOf("dir"));
        File.WriteAllText(rig.PathOf(Path.Combine("dir", "in.txt")), "in\n");
        await Headless.Until(() => Row(rig, "dir") is not null, "the folder to be listed");
        rig.Window.OpenFile(rig.PathOf(Path.Combine("dir", "in.txt")));
        await Headless.Until(() => Chosen(rig) == rig.PathOf(Path.Combine("dir", "in.txt")), "the file in the folder chosen");
        TreeView tree = rig.Find<TreeView>()!;
        tree.SelectedItems.Add(Row(rig, "a.txt")!.DataContext);

        Directory.Delete(rig.PathOf("dir"), true);
        await Headless.Until(() => Row(rig, "dir") is null, "the folder gone from the tree");

        Assert.Equal(rig.PathOf("a.txt"), Chosen(rig));
        Assert.Equal([rig.PathOf("a.txt")], tree.SelectedItems.OfType<ExplorerNode>().Select(node => node.Path));
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task What_was_copied_or_cut_is_pasted_in_the_open_folder_once_the_chosen_rows_folder_is_gone(bool cut) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        string kept = rig.PathOf(Path.Combine("keep", "k.txt"));
        await InFolder(rig, "keep", "k.txt");
        await rig.Click(Row(rig, "k.txt")!.GetVisualDescendants().OfType<TextBlock>().First());
        await BookmarkTests.ChooseRow(rig, "k.txt");
        await rig.Press(cut ? PhysicalKey.X : PhysicalKey.C, RawInputModifiers.Control);
        await InFolder(rig, "dir", "in.txt");

        Directory.Delete(rig.PathOf("dir"), true);
        await Headless.Until(() => Row(rig, "dir") is null, "the folder gone from the tree");
        await FromMenu(rig, "Paste");

        await Headless.Until(() => File.Exists(rig.PathOf("k.txt")), "the file in the open folder");
        Assert.Equal(!cut, File.Exists(kept));
        Assert.False(Directory.Exists(rig.PathOf("dir")));
    });

    [Theory]
    [InlineData("New File…")]
    [InlineData("New Folder…")]
    public Task A_folder_gone_while_the_name_is_asked_is_not_made_again_and_it_is_said(string words) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await InFolder(rig, "dir", "in.txt");
        rig.Window.NameAsker = (_, _) =>
        {
            Directory.Delete(rig.PathOf("dir"), true);
            return Task.FromResult<string?>("new");
        };

        Point row = rig.Of(Row(rig, "in.txt")!.GetVisualDescendants().OfType<TextBlock>().First()).Center;
        await FromMenu(rig, words, row);

        await Headless.Until(() => rig.Window.StatusBar.Said == ExplorerWords.FolderGone("dir"), "to be told why");
        Assert.False(Directory.Exists(rig.PathOf("dir")));
        Assert.False(Path.Exists(rig.PathOf("new")));
    });

    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public Task A_paste_into_a_folder_just_deleted_does_not_make_it_again_and_what_was_taken_is_kept(bool folder, bool cut) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        string thing = folder ? "box" : "k.txt";
        string source = rig.PathOf(Path.Combine("keep", thing));
        Directory.CreateDirectory(rig.PathOf(Path.Combine("keep", "box")));
        File.WriteAllText(rig.PathOf(Path.Combine("keep", "box", "b.txt")), "b\n");
        await InFolder(rig, "keep", "k.txt");
        await Headless.Until(() => rig.Editor.IsKeyboardFocusWithin, "the editor to have the keys");
        await BookmarkTests.ChooseRow(rig, thing);
        await rig.Press(cut ? PhysicalKey.X : PhysicalKey.C, RawInputModifiers.Control);
        await InFolder(rig, "dir", "in.txt");
        await Headless.Until(() => rig.Editor.IsKeyboardFocusWithin, "the editor to have the keys");
        await BookmarkTests.ChooseRow(rig, "in.txt");

        // Nothing is awaited between these, so the tree has not been read again and the row is still chosen.
        Directory.Delete(rig.PathOf("dir"), true);
        Assert.Equal(rig.PathOf(Path.Combine("dir", "in.txt")), Chosen(rig));
        rig.Window.KeyPressQwerty(PhysicalKey.V, RawInputModifiers.Control);
        rig.Window.KeyReleaseQwerty(PhysicalKey.V, RawInputModifiers.Control);

        Assert.False(Directory.Exists(rig.PathOf("dir")), "the deleted folder was made again");
        Assert.Equal(ExplorerWords.FolderGone("dir"), rig.Window.StatusBar.Said);
        Assert.True(Path.Exists(source));
        Assert.False(Path.Exists(rig.PathOf(thing)));

        // It is still held: once the tree has let go of the row, it goes into the open folder.
        await Headless.Until(() => Row(rig, "dir") is null, "the folder gone from the tree");
        await FromMenu(rig, "Paste");
        await Headless.Until(() => Path.Exists(rig.PathOf(thing)), "it in the open folder");
        Assert.Equal(!cut, Path.Exists(source));
    });

    [Fact]
    public Task A_cut_file_pasted_where_it_was_says_so_when_its_folder_is_gone() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await InFolder(rig, "dir", "in.txt");
        await Headless.Until(() => rig.Editor.IsKeyboardFocusWithin, "the editor to have the keys");
        await BookmarkTests.ChooseRow(rig, "in.txt");
        await rig.Press(PhysicalKey.X, RawInputModifiers.Control);

        // As above, nothing is awaited between the two.
        Directory.Delete(rig.PathOf("dir"), true);
        Assert.Equal(rig.PathOf(Path.Combine("dir", "in.txt")), Chosen(rig));
        rig.Window.KeyPressQwerty(PhysicalKey.V, RawInputModifiers.Control);
        rig.Window.KeyReleaseQwerty(PhysicalKey.V, RawInputModifiers.Control);

        Assert.Equal(ExplorerWords.FolderGone("dir"), rig.Window.StatusBar.Said);
        Assert.False(Directory.Exists(rig.PathOf("dir")));
    });

    /// <summary>Makes a folder with a file in it and opens the file, so that its row is chosen.</summary>
    private static async Task InFolder(Rig rig, string folder, string name)
    {
        string path = rig.PathOf(Path.Combine(folder, name));
        Directory.CreateDirectory(rig.PathOf(folder));
        File.WriteAllText(path, "text\n");
        await Headless.Until(() => Row(rig, folder) is not null, "the folder to be listed");
        rig.Window.OpenFile(path);
        await Headless.Until(() => Chosen(rig) == path && InView(rig, name), "the file in the folder chosen");
    }

    /// <summary>Clicks an item of the tree's menu, asked for on a row, or in the empty room under the rows.</summary>
    private static async Task FromMenu(Rig rig, string words, Point? at = null)
    {
        Rect tree = rig.Of(rig.Find<TreeView>()!);
        Point place = at ?? new(tree.Center.X, tree.Bottom - 5);
        rig.Window.MouseDown(place, MouseButton.Right);
        rig.Window.MouseUp(place, MouseButton.Right);
        await Headless.Until(() => Tool.Item(rig, words) is not null, "the tree's menu");
        await rig.Click(Tool.Item(rig, words)!);
    }

    /// <summary>On a disk only names equal but for case, which Linux allows, can change places, so the lists are given here.</summary>
    [Theory]
    [InlineData("abc", "cba")]
    [InlineData("abcd", "dbxa")]
    [InlineData("abc", "bca")]
    [InlineData("ab", "")]
    public Task Rows_that_change_places_are_moved_and_stay_the_same_rows(string before, string after) => Headless.Run(() =>
    {
        Dictionary<string, char> none = [];
        Dictionary<char, ExplorerNode> nodes = before.Union(after).ToDictionary(name => name, name => new ExplorerNode(name.ToString(), false, none));
        ExplorerNode folder = new("folder", true, none);

        folder.TakeUp([.. before.Select(name => nodes[name])]);
        folder.TakeUp([.. after.Select(name => nodes[name])]);

        Assert.Equal(after.Select(name => nodes[name]), folder.Children);
        return Task.CompletedTask;
    });

    [Fact]
    public Task A_tab_clicked_Ctrl_Tab_and_Back_each_choose_the_files_row() => Harness.Three(async rig =>
    {
        // In front now: the nested file, then zzz.txt, then a.txt.
        rig.Window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.Control);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Window.KeyReleaseQwerty(PhysicalKey.Tab, RawInputModifiers.Control);
        rig.Window.KeyReleaseQwerty(PhysicalKey.ControlLeft, RawInputModifiers.None);
        await Headless.Until(() => Chosen(rig) == rig.PathOf("zzz.txt"), "Ctrl+Tab to choose the file before");
        Assert.True(rig.Editor.IsKeyboardFocusWithin);

        await rig.Press(PhysicalKey.ArrowLeft, RawInputModifiers.Alt);
        await Headless.Until(() => rig.Text == "b\n" && Chosen(rig) == Deep(rig), "Back to choose the file left");

        await rig.Click(Tab(rig, "a.txt"));
        await Headless.Until(() => Chosen(rig) == rig.PathOf("a.txt"), "a click on a tab to choose its file");
        Assert.True(rig.Editor.IsKeyboardFocusWithin);
    });

    [Fact]
    public Task A_file_outside_the_folder_and_a_filter_with_words_leave_the_tree_as_it_was() => Harness.Three(async rig =>
    {
        TreeView tree = rig.Find<TreeView>()!;
        object? before = tree.SelectedItem;

        using TempFolder elsewhere = new();
        File.WriteAllText(elsewhere.Path("out.txt"), "out\n");
        rig.Window.OpenFile(elsewhere.Path("out.txt"));
        await Headless.Until(() => rig.Text == "out\n", "the outside file in front");
        Assert.Same(before, tree.SelectedItem);

        // The person's filter is kept, and the tree under it is left alone.
        TextBox filter = rig.Find<ExplorerView>()!.Filter;
        rig.Window.OpenFile(rig.PathOf("a.txt"));
        await Headless.Until(() => Chosen(rig) == rig.PathOf("a.txt"), "a.txt chosen");
        filter.Text = "zzz";
        rig.Window.OpenFile(rig.PathOf("zzz.txt"));
        await Headless.Until(() => rig.Text == "z\n", "zzz.txt in front");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Equal("zzz", filter.Text);
        Assert.Equal(rig.PathOf("a.txt"), Chosen(rig));
    });

    [Fact]
    public Task With_the_setting_off_the_tree_is_left_and_Locate_still_works() => Harness.Three(async rig =>
    {
        ((IExplorerHost)rig.Window).FollowsEditor = false;
        Assert.False(Settings.Load().AlwaysSelectOpenedFile);

        rig.Window.OpenFile(rig.PathOf("a.txt"));
        await Headless.Until(() => rig.Text == "a\n", "a.txt in front");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.NotEqual(rig.PathOf("a.txt"), Chosen(rig));

        await rig.Click(rig.Find<ExplorerView>()!.Locate);
        await Headless.Until(() => Chosen(rig) == rig.PathOf("a.txt"), "Locate to choose it");

        // Turned on again, it follows at once.
        rig.Window.OpenFile(rig.PathOf("zzz.txt"));
        ((IExplorerHost)rig.Window).FollowsEditor = true;
        await Headless.Until(() => Chosen(rig) == rig.PathOf("zzz.txt"), "following again");
    });

    [Fact]
    public Task The_Explorers_Options_item_flips_the_setting_and_shows_it_ticked() => Harness.Three(async rig =>
    {
        await Tool.Open(rig, "explorer");
        Assert.True(Tool.Item(rig, "Always Select Opened File")!.IsChecked);
        await rig.Click(Tool.Item(rig, "Always Select Opened File")!);
        await Headless.Until(() => !Settings.Load().AlwaysSelectOpenedFile, "the setting turned off from the menu");

        rig.Window.OpenFile(rig.PathOf("a.txt"));
        await Headless.Until(() => rig.Text == "a\n", "a.txt in front");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.NotEqual(rig.PathOf("a.txt"), Chosen(rig));

        await Tool.Open(rig, "explorer");
        Assert.False(Tool.Item(rig, "Always Select Opened File")!.IsChecked);
        // Turned on again, it follows at once.
        await rig.Click(Tool.Item(rig, "Always Select Opened File")!);
        await Headless.Until(() => Chosen(rig) == rig.PathOf("a.txt") && Settings.Load().AlwaysSelectOpenedFile, "the setting on again, following");
    });

    [Fact]
    public Task The_setting_is_on_at_first_and_its_check_box_flips_and_keeps_it() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        Settings settings = new();
        Assert.True(settings.AlwaysSelectOpenedFile);

        SettingsWindow window = new(settings);
        window.Show();
        window.Body.Show(Pages.Explorer);
        CheckBox box = (CheckBox)window.Body.RowOf(Declared.AlwaysSelectOpenedFile)!.Editor;
        Assert.True(box.IsChecked);

        box.IsChecked = false;
        Assert.False(settings.AlwaysSelectOpenedFile);
        Assert.False(Settings.Load().AlwaysSelectOpenedFile);

        box.IsChecked = true;
        Assert.True(Settings.Load().AlwaysSelectOpenedFile);
        window.Close();
        await Task.CompletedTask;
    });

    private static class Harness
    {
        /// <summary>A window with a.txt, zzz.txt and the nested file open, the nested one in front.</summary>
        public static Task Three(Func<Rig, Task> test) => Headless.Run(async () =>
        {
            using Rig rig = await Filled();
            rig.Window.OpenFile(rig.PathOf("zzz.txt"));
            rig.Window.OpenFile(Deep(rig));
            await Headless.Until(() => Chosen(rig) == Deep(rig), "the nested file chosen");
            await test(rig);
        });
    }

    /// <summary>A window on a folder of eighty files, a last one, and a file two folders down, a.txt open.</summary>
    private static async Task<Rig> Filled()
    {
        Rig rig = await Rig.Open("a.txt", "a\n");
        for (int i = 0; i < 80; i++)
        {
            File.WriteAllText(rig.PathOf($"f{i:00}.txt"), "f\n");
        }
        File.WriteAllText(rig.PathOf("zzz.txt"), "z\n");
        Directory.CreateDirectory(Path.GetDirectoryName(Deep(rig))!);
        File.WriteAllText(Deep(rig), "b\n");
        await Headless.Until(() => Row(rig, "zzz.txt") is not null || rig.Find<TreeView>()!.GetVisualDescendants().OfType<TreeViewItem>().Any(row => row.DataContext is ExplorerNode { Name: "sub" }),
            "the new files in the tree");
        return rig;
    }

    private static string Deep(Rig rig) => rig.PathOf(Path.Combine("sub", "deep", "b.txt"));

    private static string? Chosen(Rig rig) => (rig.Find<ExplorerView>()!.Tree.SelectedItem as ExplorerNode)?.Path;

    private static TreeViewItem? Row(Rig rig, string name) => rig.Find<TreeView>()!.GetVisualDescendants().OfType<TreeViewItem>()
        .FirstOrDefault(row => row.DataContext is ExplorerNode node && node.Name == name && row.IsEffectivelyVisible);

    /// <summary>Whether the file's row is drawn and lies within the tree's own bounds.</summary>
    private static bool InView(Rig rig, string name)
    {
        TreeView tree = rig.Find<TreeView>()!;
        return Row(rig, name) is { Bounds.Height: > 0 } row && rig.Of(tree).Contains(rig.Of(row).Center);
    }

    private static Control Tab(Rig rig, string title) => rig.Window.GetVisualDescendants().OfType<TabHeader>()
        .First(tab => tab.IsEffectivelyVisible && tab.GetVisualDescendants().OfType<TextBlock>().First().Text == title);

    private sealed class TempFolder : IDisposable
    {
        private readonly string folder = Directory.CreateTempSubdirectory("nibbles-outside-").FullName;

        public string Path(string name) => System.IO.Path.Combine(folder, name);

        public void Dispose()
        {
            try
            {
                Directory.Delete(folder, true);
            }
            catch (IOException)
            {
                // Left for the system's clean-up.
            }
        }
    }
}
