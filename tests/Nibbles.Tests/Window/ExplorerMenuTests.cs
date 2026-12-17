using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The Explorer's right-click menu and its files cut, copied and pasted, and what puts the panels away.</summary>
public sealed class ExplorerMenuTests
{
    [Fact]
    public Task A_rows_menu_offers_what_can_be_done_with_the_file() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await Headless.Until(() => Row(rig, "a.txt") is { Bounds.Height: > 0 }, "the file in the tree");

        Point at = rig.Of(Row(rig, "a.txt")!.GetVisualDescendants().OfType<TextBlock>().First()).Center;
        rig.Window.MouseMove(at);
        rig.Window.MouseDown(at, MouseButton.Right);
        rig.Window.MouseUp(at, MouseButton.Right);

        await Headless.Until(() => Item(rig, "Copy Relative Path") is not null, "the row's menu");
        Assert.False(Item(rig, "Paste")!.IsEnabled);
        Assert.False(Item(rig, "Add to .gitignore")!.IsEnabled);
        rig.Shot("menu-explorer");
    });

    [Fact]
    public Task A_file_copied_and_pasted_gets_a_name_of_its_own_and_a_cut_one_moves() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Directory.CreateDirectory(rig.PathOf("sub"));
        await Headless.Until(() => Row(rig, "sub") is { Bounds.Height: > 0 } && Row(rig, "a.txt") is { Bounds.Height: > 0 }, "the folder in the tree");

        await Choose(rig, "a.txt");
        await rig.Press(PhysicalKey.C, RawInputModifiers.Control);
        await rig.Press(PhysicalKey.V, RawInputModifiers.Control);
        await Headless.Until(() => File.Exists(rig.PathOf("a - copy.txt")), "the copy");

        await Headless.Until(() => Row(rig, "a - copy.txt") is { Bounds.Height: > 0 }, "the copy in the tree");
        await Choose(rig, "a - copy.txt");
        await rig.Press(PhysicalKey.X, RawInputModifiers.Control);
        await Choose(rig, "sub");
        await rig.Press(PhysicalKey.V, RawInputModifiers.Control);

        await Headless.Until(() => File.Exists(rig.PathOf(Path.Combine("sub", "a - copy.txt"))), "the file moved");
        Assert.False(File.Exists(rig.PathOf("a - copy.txt")));
    });

    [Fact]
    public Task Cut_and_Copy_are_the_lists_keys_and_the_menu_offers_Paste_once_a_file_is_held() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await Headless.Until(() => Row(rig, "a.txt") is { Bounds.Height: > 0 }, "the file in the tree");
        string? Said() => rig.Window.GetVisualDescendants().OfType<Nibbles.Ui.StatusBar>().First().Said;
        await Choose(rig, "a.txt");

        // Ctrl+C and Ctrl+X reach the Explorer through ListKeys' Copy and Cut acts, each saying what it holds.
        await rig.Press(PhysicalKey.C, RawInputModifiers.Control);
        Assert.Equal("Copied a.txt.", Said());
        await rig.Press(PhysicalKey.X, RawInputModifiers.Control);
        Assert.Equal("Cut a.txt: paste to move it.", Said());

        Point at = rig.Of(Row(rig, "a.txt")!.GetVisualDescendants().OfType<TextBlock>().First()).Center;
        rig.Window.MouseMove(at);
        rig.Window.MouseDown(at, MouseButton.Right);
        rig.Window.MouseUp(at, MouseButton.Right);
        await Headless.Until(() => Item(rig, "Paste") is not null, "the row's menu");
        Assert.True(Item(rig, "Paste")!.IsEnabled);
        await rig.Press(PhysicalKey.Escape);
    });

    [Fact]
    public Task Ctrl_click_chooses_several_rows_and_Compare_Files_opens_one_diff_tab_of_the_two() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\ntwo\n");
        File.WriteAllText(rig.PathOf("b.txt"), "one\n2\n");
        File.WriteAllText(rig.PathOf("c.txt"), "other\n");
        ((Nibbles.App.SourceControl.ISourceControlHost)rig.Window).Refresh();
        await Headless.Until(() => Row(rig, "b.txt") is { Bounds.Height: > 0 } && Row(rig, "c.txt") is { Bounds.Height: > 0 }, "the files in the tree");
        TreeView tree = rig.Find<TreeView>()!;
        tree.SelectedItem = Row(rig, "a.txt")!.DataContext;

        Point at = rig.Of(Row(rig, "b.txt")!.GetVisualDescendants().OfType<TextBlock>().First()).Center;
        rig.Window.MouseMove(at);
        rig.Window.MouseDown(at, MouseButton.Left, RawInputModifiers.Control);
        rig.Window.MouseUp(at, MouseButton.Left, RawInputModifiers.Control);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        Assert.Equal(2, tree.SelectedItems.Count);
        // Only a click with Ctrl held chooses more: nothing was opened by it.
        Assert.DoesNotContain(((Nibbles.App.SourceControl.ISourceControlHost)rig.Window).OpenTabs, tab => tab.Title.StartsWith("b.txt", StringComparison.Ordinal));
        rig.Shot("explorer-two-chosen");

        rig.Window.MouseDown(at, MouseButton.Right);
        rig.Window.MouseUp(at, MouseButton.Right);
        await Headless.Until(() => Item(rig, "Compare Files") is not null, "the menu of two rows");
        Assert.Equal(2, tree.SelectedItems.Count);
        Item(rig, "Compare Files")!.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));

        await Headless.Until(() => Diffs(rig).Count == 1, "the diff tab");
        Nibbles.App.SourceControl.DiffTab diff = Diffs(rig)[0];
        Assert.Equal("a.txt ↔ b.txt", diff.Title);
        Assert.False(diff.CanEdit);
        rig.Shot("compare-files");
    });

    [Fact]
    public Task With_one_file_chosen_Compare_With_asks_for_the_second_from_the_file_list() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        File.WriteAllText(rig.PathOf("b.txt"), "two\n");
        ((Nibbles.App.SourceControl.ISourceControlHost)rig.Window).Refresh();
        await Headless.Until(() => Row(rig, "b.txt") is { Bounds.Height: > 0 }, "the files in the tree");
        await Choose(rig, "a.txt");

        Point at = rig.Of(Row(rig, "a.txt")!.GetVisualDescendants().OfType<TextBlock>().First()).Center;
        rig.Window.MouseMove(at);
        rig.Window.MouseDown(at, MouseButton.Right);
        rig.Window.MouseUp(at, MouseButton.Right);
        await Headless.Until(() => Item(rig, "Compare With…") is not null, "the menu of one row");
        Assert.Null(Item(rig, "Compare Files"));
        Item(rig, "Compare With…")!.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));

        await Headless.Until(() => rig.Window.GetVisualDescendants().OfType<TextBlock>().Any(text => text.IsEffectivelyVisible && text.Text == "Compare a.txt With"), "the file list");
        await rig.Type("b.txt");
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        await rig.Press(PhysicalKey.Enter);

        await Headless.Until(() => Diffs(rig).Count == 1, "the diff tab");
        Assert.Equal("a.txt ↔ b.txt", Diffs(rig)[0].Title);
    });

    private static List<Nibbles.App.SourceControl.DiffTab> Diffs(Rig rig) => [.. ((Nibbles.App.SourceControl.ISourceControlHost)rig.Window).OpenTabs.OfType<Nibbles.App.SourceControl.DiffTab>()];

    [Fact]
    public Task Every_panel_can_be_put_away_and_brought_back() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        double across = rig.Editor.Bounds.Width;

        await Command(rig, "Hide or Restore All Panels");
        await Headless.Until(() => rig.Editor.Bounds.Width > across, "the side panel to go");
        await Command(rig, "Hide or Restore All Panels");
        await Headless.Until(() => rig.Editor.Bounds.Width == across, "the side panel to come back");
    });

    private static async Task Command(Rig rig, string name)
    {
        await rig.Press(PhysicalKey.P, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type(name);
        await rig.Press(PhysicalKey.Enter);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
    }

    /// <summary>Chooses a row of the tree without opening it, and gives the tree the keys.</summary>
    private static async Task Choose(Rig rig, string name)
    {
        TreeViewItem row = Row(rig, name)!;
        TreeView tree = rig.Find<TreeView>()!;
        tree.SelectedItem = row.DataContext;
        await Headless.Pass(TimeSpan.FromMilliseconds(20));
        Row(rig, name)!.Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(20));
    }

    private static TreeViewItem? Row(Rig rig, string name) => rig.Window.GetVisualDescendants().OfType<TreeViewItem>()
        .FirstOrDefault(row => row.IsEffectivelyVisible && row.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault()?.Text == name);

    private static MenuItem? Item(Rig rig, string name) => rig.Window.GetVisualDescendants().OfType<MenuItem>()
        .SingleOrDefault(item => item.IsEffectivelyVisible && AutomationProperties.GetName(item) == name);
}
