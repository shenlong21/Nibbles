using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Docking;
using Nibbles.App.Problems;
using Nibbles.App.Terminals;
using Nibbles.Core.Remote;
using Nibbles.Core.State;
using Nibbles.Core.Theming;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The tool windows keep one look (docs/side-panels.md).</summary>
public sealed class PanelTests
{
    private const RawInputModifiers CtrlShift = RawInputModifiers.Control | RawInputModifiers.Shift;

    [Fact]
    public Task A_file_and_a_folder_at_one_level_have_their_icons_in_line() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Directory.CreateDirectory(rig.PathOf("folder"));
        await Headless.Until(() => Rows(rig).Count == 2, "the folder to be listed");

        double[] starts = [.. Rows(rig).Select(row => rig.Of(row.GetVisualDescendants().OfType<PathIcon>()
            .First(icon => icon.Bounds.Width == Sizes.Icon && icon.IsEffectivelyVisible)).X)];

        Assert.Equal(starts[0], starts[1]);
        rig.Shot("panel-explorer");
    });

    [Fact]
    public Task The_explorers_header_selects_the_open_file_closes_the_folders_and_hides_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Directory.CreateDirectory(rig.PathOf("folder"));
        File.WriteAllText(rig.PathOf(Path.Combine("folder", "deep.txt")), "d\n");
        rig.Window.OpenFile(rig.PathOf(Path.Combine("folder", "deep.txt")));
        await Headless.Until(() => Rows(rig).Count == 2, "the folder to be listed");
        TreeView tree = rig.Find<TreeView>()!;

        await rig.Click(Header(rig, IconKeys.Locate));
        await Headless.Until(() => Rows(rig).Count == 3 && tree.SelectedItem is not null, "the open file to be selected");

        await rig.Click(Header(rig, IconKeys.CollapseAll));
        await Headless.Until(() => Rows(rig).Count == 2, "the folder to close");

        await rig.Click(Header(rig, IconKeys.Minimize));
        await Headless.Until(() => rig.Find<PanelView>() is null, "the Explorer to slide shut");
    });

    [Fact]
    public Task The_sidebar_slides_open_and_shut_while_resizing_the_editor() => Headless.Run(async () =>
    {
        using HeldClock clock = new();
        using Rig rig = await Rig.Open("a.txt", "a\n");
        ToolHost tools = rig.Window.Tools;
        double fullWidth = tools.SideWidth;
        double openEditorLeft = rig.Of(rig.Editor).Left;

        tools.Toggle(ToolWindowIds.Explorer);
        Assert.False(tools.IsShown(ToolWindowIds.Explorer));
        Assert.Equal(fullWidth, tools.SideWidth);
        // Part of the way, the panel is still sliding shut rather than vanishing at once.
        clock.Pass(Timing.Slide / 4);
        await Headless.Until(() => rig.Of(rig.Editor).Left < openEditorLeft - 1, "the Explorer to begin to slide shut");
        Assert.NotNull(rig.Find<PanelView>());
        double midCloseEditorLeft = rig.Of(rig.Editor).Left;

        clock.Pass(Timing.Slide);
        await Headless.Until(() => rig.Find<PanelView>() is null, "the Explorer to finish sliding shut");
        Assert.Equal(fullWidth, tools.SideWidth);
        await Headless.Until(() => rig.Of(rig.Editor).Left < midCloseEditorLeft, "the editor to take the room");
        double closedEditorLeft = rig.Of(rig.Editor).Left;

        tools.Toggle(ToolWindowIds.Explorer);
        Assert.True(tools.IsShown(ToolWindowIds.Explorer));
        clock.Pass(Timing.Slide / 4);
        await Headless.Until(() => rig.Of(rig.Editor).Left > closedEditorLeft + (fullWidth / 4), "the Explorer to begin to slide open");
        Assert.True(rig.Of(rig.Editor).Left < openEditorLeft - 1, "the Explorer is open before its time");

        clock.Pass(Timing.Slide);
        await Headless.Until(() => Math.Abs(rig.Of(rig.Editor).Left - openEditorLeft) < 0.5, "the Explorer to finish sliding open");
        Assert.Equal(fullWidth, tools.SideWidth);
    });

    [Fact]
    public Task A_side_opened_in_a_narrow_window_has_its_own_width_again_in_a_wide_one() => Headless.Run(async () =>
    {
        const double chosen = 600;
        using Rig rig = await Rig.Open("a.txt", "a\n");
        ToolHost tools = rig.Window.Tools;
        tools.SideWidth = chosen;
        tools.Toggle(ToolWindowIds.Explorer);
        await Headless.Until(() => rig.Find<PanelView>() is null, "the Explorer to slide shut");

        rig.Window.Width = 700;
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        tools.Toggle(ToolWindowIds.Explorer);
        await Headless.Until(() => rig.Find<PanelView>() is { Bounds.Width: > Sizes.SideLeast and < chosen }, "the Explorer in the room there is");
        await Headless.Pass(Timing.Slide + Timing.Slide);

        rig.Window.Width = 1400;
        await Headless.Until(() => rig.Find<PanelView>() is { Bounds.Width: chosen }, "the Explorer at the width it was given");
    });

    [Fact]
    public Task With_little_room_one_side_gives_way_as_the_other_slides_in_and_not_in_one_step() => Headless.Run(async () =>
    {
        const double chosen = 600;
        using HeldClock clock = new();
        using Rig rig = await Rig.Open("a.txt", "a\n");
        ToolHost tools = rig.Window.Tools;
        rig.Window.Width = 1200;
        tools.Move(ToolWindowIds.Git, ToolSpot.RightTop);
        tools.Show(ToolWindowIds.Explorer);
        if (tools.IsShown(ToolWindowIds.Git))
        {
            tools.Toggle(ToolWindowIds.Git);
        }
        clock.Pass(Timing.Slide * 2);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        tools.SideWidth = chosen;
        tools.RightWidth = 500;
        SideArea left = rig.Window.GetVisualDescendants().OfType<SideArea>().First();
        await Headless.Until(() => left.Bounds.Width is chosen, "the left side at its width");

        tools.Show(ToolWindowIds.Git);
        List<double> widths = [chosen];
        for (int step = 0; step < 24; step++)
        {
            clock.Pass(Timing.Slide / 20);
            // A frame to move, and one to be laid out.
            await Headless.Pass(TimeSpan.FromMilliseconds(5));
            await Headless.Pass(TimeSpan.FromMilliseconds(5));
            widths.Add(left.Bounds.Width);
        }
        Assert.True(widths[^1] < chosen - 200, $"the left side gave no room: {string.Join(' ', widths)}");
        double most = widths.Zip(widths.Skip(1), (before, after) => before - after).Max();
        Assert.True(most < (chosen - widths[^1]) / 2, $"the left side jumped by {most}: {string.Join(' ', widths)}");
    });

    [Fact]
    public Task A_side_on_its_way_in_is_not_dragged() => Headless.Run(async () =>
    {
        using HeldClock clock = new();
        using Rig rig = await Rig.Open("a.txt", "a\n");
        ToolHost tools = rig.Window.Tools;
        HairlineSplitter[] splitters = [.. rig.Window.GetVisualDescendants().OfType<HairlineSplitter>()];
        Assert.All(splitters, splitter => Assert.True(splitter.IsHitTestVisible));
        tools.Toggle(ToolWindowIds.Explorer);
        Assert.Contains(splitters, splitter => !splitter.IsHitTestVisible);
        clock.Pass(Timing.Slide * 2);
        await Headless.Until(() => splitters.All(splitter => splitter.IsHitTestVisible), "the splitter to be there to drag again");
    });

    [Fact]
    public Task A_folder_slides_open_and_shut_in_the_explorer() => Headless.Run(async () =>
    {
        using HeldClock clock = new();
        using Rig rig = await Rig.Open("a.txt", "a\n");
        string folder = rig.PathOf("folder");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "one.txt"), "1\n");
        File.WriteAllText(Path.Combine(folder, "two.txt"), "2\n");
        File.WriteAllText(Path.Combine(folder, "three.txt"), "3\n");
        await Headless.Until(() => Rows(rig).Count == 2, "the folder to be listed");

        TreeViewItem folderRow = Rows(rig).Single(row => row.DataContext is Nibbles.App.Explorer.ExplorerNode { IsFolder: true });
        TreeFold fold = folderRow.GetVisualDescendants().OfType<TreeFold>().First();
        Nibbles.App.Explorer.ExplorerNode node = (Nibbles.App.Explorer.ExplorerNode)folderRow.DataContext!;

        node.IsExpanded = true;
        clock.Pass(Timing.Slide / 4);
        await Headless.Until(() => fold.Bounds.Height > 1, "the folder to begin to open");
        Assert.True(fold.Bounds.Height < (Sizes.Row * 3) - 1, "the folder is open before its time");
        rig.Shot("folder-sliding");

        clock.Pass(Timing.Slide);
        await Headless.Until(() => Math.Abs(fold.Bounds.Height - (Sizes.Row * 3)) < 1, "the folder to finish expanding");
        Assert.Equal(5, Rows(rig).Count);

        node.IsExpanded = false;
        clock.Pass(Timing.Slide / 4);
        await Headless.Until(() => fold.Bounds.Height < (Sizes.Row * 3) - 1, "the folder to begin to close");
        Assert.True(fold.IsVisible && fold.Bounds.Height > 1, "the folder is shut before its time");

        clock.Pass(Timing.Slide);
        await Headless.Until(() => !fold.IsVisible, "the folder to finish collapsing");
        Assert.Equal(2, Rows(rig).Count);
    });

    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public Task The_stripe_parts_its_upper_and_lower_windows_with_a_rule(string appearance) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        try
        {
            new Settings { Theme = "Passenger", Appearance = appearance }.ApplyTheme(Application.Current!);
            await Headless.Pass(TimeSpan.FromMilliseconds(150));
            RuleParts(rig);
            rig.Shot("stripe-rule-" + appearance.ToLowerInvariant());
        }
        finally
        {
            new Settings().ApplyTheme(Application.Current!);
        }
    });

    private static void RuleParts(Rig rig)
    {
        Stripe stripe = rig.Find<Stripe>()!;
        Button lower = rig.Window.Tools.ButtonOf(ToolWindowIds.Bookmarks)!;
        Border rule = stripe.GetVisualDescendants().OfType<Border>().Single(border => border.Height == Hairlines.Width && border.IsEffectivelyVisible);
        Button upper = stripe.GetVisualDescendants().OfType<Button>().Where(button => rig.Of(button).Bottom <= rig.Of(rule).Top).MaxBy(button => rig.Of(button).Bottom)!;

        // The rule is as wide as a button's icon, a wide step from the last upper button and from the first lower one.
        Assert.Equal(Sizes.StripeRule, rule.Bounds.Width);
        Assert.Equal(rig.Of(upper).Bottom + Gaps.Wide, rig.Of(rule).Top);
        Assert.Equal(rig.Of(rule).Bottom + Gaps.Wide, rig.Of(lower).Top);

        // It is drawn: its pixels differ from the stripe's own ground beside it.
        int y = (int)rig.Of(rule).Center.Y;
        uint ground = Pixel(rig, (int)rig.Of(stripe).Left + 1, y);
        uint drawn = Pixel(rig, (int)rig.Of(rule).Center.X, y);
        Assert.NotEqual(ground, drawn);
    }

    [Fact]
    public Task The_stripe_stands_clear_of_the_title_bar_and_marks_the_open_window() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Stripe stripe = rig.Find<Stripe>()!;
        List<Button> buttons = [.. stripe.GetVisualDescendants().OfType<Button>()];

        Assert.Equal(rig.Of(stripe).Top + Gaps.Small, rig.Of(buttons[0]).Top);
        Assert.Equal(rig.Of(buttons[0]).Bottom + Gaps.Tight, rig.Of(buttons[1]).Top);
        Assert.Equal(rig.Of(stripe).Bottom - Gaps.Small, buttons.Max(button => rig.Of(button).Bottom));
        Assert.True(Marked(buttons[0]));
        Assert.False(Marked(buttons[1]));

        await rig.Click(buttons[1]);

        Assert.False(Marked(buttons[0]));
        Assert.True(Marked(buttons[1]));

        static bool Marked(Button button) => button.GetVisualDescendants().OfType<ChosenMark>().Single().IsVisible;
    });

    [Fact]
    public Task A_line_divides_the_side_panel_from_the_bottom_panel() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a");
        await rig.Press(PhysicalKey.M, CtrlShift);
        await Headless.Until(() => rig.Find<ProblemsView>() is { Bounds.Height: > 0 }, "the problems to show");
        HairlineSplitter splitter = rig.Window.GetVisualDescendants().OfType<HairlineSplitter>().Single(each => each.Name == "Splitter");

        // Beside the problems, where the panels on both sides have the same ground.
        Rect across = rig.Of(splitter);
        int y = (int)rig.Of(rig.Find<ProblemsView>()!).Center.Y;
        uint ground = Pixel(rig, (int)across.Left, y);

        Assert.Contains(Enumerable.Range((int)across.Left, (int)across.Width), x => Pixel(rig, x, y) != ground);
        rig.Shot("panel-divider");
    });

    [Fact]
    public Task Structure_and_Local_History_rows_start_where_the_trees_do() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.md", "# One\n");
        await Headless.Until(() => Rows(rig).Count == 1, "the file to be listed");
        double start = rig.Of(Rows(rig)[0].GetVisualDescendants().OfType<PathIcon>()
            .First(icon => icon.Bounds.Width == Sizes.Icon && icon.IsEffectivelyVisible)).X;

        // Their stripe buttons are the fourth and fifth.
        foreach (int button in new[] { 3, 4 })
        {
            await rig.Click(rig.Find<Stripe>()!.GetVisualDescendants().OfType<Button>().ElementAt(button));
            await Headless.Until(() => Row(rig.Find<PanelView>()) is { Bounds.Height: > 0 }, "the row");
            ListBoxItem row = Row(rig.Find<PanelView>())!;
            Control lead = row.GetVisualDescendants().OfType<DockPanel>().First().Children.OfType<Control>()
                .First(child => child is PathIcon or Border);

            Assert.Equal(Sizes.Row, row.Bounds.Height);
            Assert.Equal(start, rig.Of(lead).X);
        }
    });

    [Fact]
    public Task Bookmark_rows_are_as_high_as_the_trees_and_start_where_their_icons_do() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\ntwo\n");
        await Headless.Until(() => Rows(rig).Count == 1, "the file to be listed");
        double start = rig.Of(Rows(rig)[0].GetVisualDescendants().OfType<PathIcon>()
            .First(icon => icon.Bounds.Width == Sizes.Icon && icon.IsEffectivelyVisible)).X;

        await rig.Press(PhysicalKey.K, RawInputModifiers.Control);
        await rig.Press(PhysicalKey.K, RawInputModifiers.Control);
        await rig.Press(PhysicalKey.K, RawInputModifiers.Control);
        await rig.Press(PhysicalKey.W, RawInputModifiers.Control);
        await Headless.Until(() => Row(rig.Find<Nibbles.App.Bookmarks.BookmarksView>()) is { Bounds.Height: > 0 }, "the bookmark to be listed");

        ListBoxItem row = Row(rig.Find<Nibbles.App.Bookmarks.BookmarksView>())!;
        Control lead = row.GetVisualDescendants().OfType<DockPanel>().First().Children.OfType<Control>().First(child => child is PathIcon or Border);
        Assert.Equal(Sizes.Row, row.Bounds.Height);
        Assert.Equal(start, rig.Of(lead).X);
        Assert.Contains(StyleClasses.Rows, row.FindAncestorOfType<ListBox>()!.Classes);
    });

    [Fact]
    public Task Problems_and_the_terminal_share_one_bar() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("bad.json", "{ \n  \"a\" 1\n}\n");
        await rig.Press(PhysicalKey.M, CtrlShift);
        await Headless.Until(() => Row(rig.Find<ProblemsView>()) is { Bounds.Height: > 0 }, "the problem to be listed");
        (Rect title, uint ground) = Bar(rig, rig.Find<ProblemsView>()!, "Problems");

        // A file's icon stands under the bar's title, and its count right after its name.
        ListBoxItem file = Row(rig.Find<ProblemsView>())!;
        Assert.Equal(title.Left, rig.Of(file.GetVisualDescendants().OfType<PathIcon>().First()).Left);
        Assert.True(rig.Of(file.GetVisualDescendants().OfType<Border>().Last(border => border.Child is TextBlock)).Right < rig.Of(file).Center.X);
        rig.Shot("panel-problems");

        await rig.Press(PhysicalKey.Backquote, RawInputModifiers.Control);
        await Headless.Until(() => rig.Find<TerminalPanel>() is { Bounds.Height: > 0 }, "the terminal to show");
        (Rect other, uint same) = Bar(rig, rig.Find<TerminalPanel>()!, "Terminal");

        Assert.Equal(title, other.WithWidth(title.Width));
        Assert.Equal(ground, same);
        rig.Shot("panel-terminal");
    });

    [Fact]
    public Task Source_control_rows_are_as_high_as_the_trees() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Git(rig, "init", "-q");

        await rig.Press(PhysicalKey.G, CtrlShift);
        await Headless.Until(() => Row(rig) is { Bounds.Height: > 0 }, "the changes to be listed");

        ListBoxItem row = Row(rig)!;
        Assert.Equal(Sizes.Row, row.Bounds.Height);
        Assert.Contains(StyleClasses.Rows, row.FindAncestorOfType<ListBox>()!.Classes);
        rig.Shot("panel-source-control");
    });

    [Fact]
    public Task A_connection_is_one_row() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        new ConnectionStore(DataFolder.Of("connections.json"))
            .Save(Path.GetDirectoryName(rig.PathOf("a.txt"))!, new Connection(Guid.NewGuid(), "database", "db.example.com", 22, "admin"));

        // Its stripe button is the third.
        Button stripe = rig.Find<Stripe>()!.GetVisualDescendants().OfType<Button>().ElementAt(2);
        await rig.Click(stripe);
        await Headless.Until(() => Row(rig) is { Bounds.Height: > 0 }, "the connection to be listed");

        Assert.Equal(Sizes.Row, Row(rig)!.Bounds.Height);
        rig.Shot("panel-connections");
    });

    private static List<TreeViewItem> Rows(Rig rig) =>
        [.. rig.Window.GetVisualDescendants().OfType<TreeViewItem>().Where(item => item.IsEffectivelyVisible)];

    /// <summary>The button with this icon in the side panel's header.</summary>
    private static Button Header(Rig rig, string icon) => rig.Find<ToolPane>()!.GetVisualDescendants().OfType<Button>()
        .First(button => button.IsEffectivelyVisible
            && button.GetVisualDescendants().OfType<PathIcon>().Any(glyph => glyph.Data == Icons.Get(icon)));

    /// <summary>The colour the window draws at a point.</summary>
    private static uint Pixel(Rig rig, int x, int y)
    {
        using WriteableBitmap frame = rig.Window.CaptureRenderedFrame()!;
        using ILockedFramebuffer pixels = frame.Lock();
        return (uint)Marshal.ReadInt32(pixels.Address, (y * pixels.RowBytes) + (x * sizeof(uint)));
    }

    private static ListBoxItem? Row(Rig rig) => Row(rig.Find<PanelView>());

    private static ListBoxItem? Row(Control? view) => view?.GetVisualDescendants().OfType<ListBoxItem>()
        .FirstOrDefault(item => item.IsEffectivelyVisible);

    /// <summary>Where a bottom window's title stands, and the ground its bar is drawn on.</summary>
    private static (Rect Title, uint Ground) Bar(Rig rig, Control view, string title)
    {
        Rect at = rig.Of(view.GetVisualDescendants().OfType<TextBlock>().First(text => text.Text == title && text.IsEffectivelyVisible));
        return (at, Pixel(rig, (int)rig.Of(view).Left + 2, (int)at.Center.Y));
    }

    private static void Git(Rig rig, params string[] arguments)
    {
        ProcessStartInfo start = new("git") { WorkingDirectory = Path.GetDirectoryName(rig.PathOf("a.txt")) };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start)!;
        process.WaitForExit();
    }
}
