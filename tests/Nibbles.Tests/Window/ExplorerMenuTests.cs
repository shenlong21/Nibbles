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
        .FirstOrDefault(row => row.IsEffectivelyVisible && row.GetVisualDescendants().OfType<TextBlock>().First().Text == name);

    private static MenuItem? Item(Rig rig, string name) => rig.Window.GetVisualDescendants().OfType<MenuItem>()
        .SingleOrDefault(item => item.IsEffectivelyVisible && AutomationProperties.GetName(item) == name);
}
