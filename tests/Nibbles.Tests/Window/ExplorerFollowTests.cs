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
