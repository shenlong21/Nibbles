using System.Diagnostics;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App.Docking;
using Nibbles.App.Explorer;
using Nibbles.App.Problems;
using Nibbles.Core.Theming;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Every tool window's header, its Options menu (from ⋮ and from a right click on its stripe button), Move to,
/// Maximize, Reset Layout, and the mark of the window that has the keys.</summary>
public sealed class ToolWindowOptionsTests
{
    private static readonly string[] All =
        [ToolWindowIds.Explorer, ToolWindowIds.Git, ToolWindowIds.Connections, ToolWindowIds.Structure, ToolWindowIds.History,
            ToolWindowIds.Find, ToolWindowIds.Problems, ToolWindowIds.Terminal];

    [Fact]
    public Task Every_header_has_its_own_buttons_then_Options_then_Hide_and_the_stripe_button_opens_the_same_menu() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        ToolHost tools = rig.Window.Tools;
        foreach (string id in All)
        {
            tools.Place(id, true);
            await Headless.Pass(TimeSpan.FromMilliseconds(50));
            ToolHeader header = Tool.Header(rig, id);
            Assert.True(header.IsEffectivelyVisible, id);
            List<Button> buttons = Tool.Buttons(rig, header);
            Assert.Equal(["Options", "Hide"], buttons.TakeLast(2).Select(Tool.Name));

            await rig.Click(buttons[^2]);
            await Headless.Until(() => Tool.Names(rig).Contains("Move to"), $"{id}'s Options");
            List<string> fromHeader = Tool.Names(rig);
            await Tool.Close(rig);

            await rig.RightClick(tools.ButtonOf(id)!);
            await Headless.Until(() => Tool.Names(rig).Contains("Move to"), $"{id}'s stripe button's menu");
            Assert.Equal(fromHeader, Tool.Names(rig));
            await Tool.Close(rig);
            tools.Place(id, false);
        }
        // Its own buttons come before ⋮: the Explorer's two.
        tools.Place(ToolWindowIds.Explorer, true);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        Assert.True(Tool.Buttons(rig, Tool.Header(rig, ToolWindowIds.Explorer)).Count >= 4);
        rig.Window.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await Tool.Open(rig, ToolWindowIds.Explorer);
        rig.Shot("options-explorer-dark");
        await Tool.Close(rig);
        rig.Window.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await Tool.Open(rig, ToolWindowIds.Explorer);
        rig.Shot("options-explorer-light");
    });

    [Fact]
    public Task Options_holds_the_windows_own_items_then_Move_to_Maximize_Reset_Layout_and_Hide() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        ToolHost tools = rig.Window.Tools;

        await Tool.Open(rig, ToolWindowIds.Explorer);
        Assert.Equal(["Always Select Opened File", "Explorer Settings…", "Move to", "Maximize", "Reset Layout", "Hide"], Tool.Names(rig));
        Assert.True(Tool.Item(rig, "Always Select Opened File")!.IsChecked);
        // The six places, the one it is in ticked.
        MenuItem moveTo = Tool.Item(rig, "Move to")!;
        Assert.Equal(["Left Top", "Left Bottom", "Right Top", "Right Bottom", "Bottom Left", "Bottom Right"],
            moveTo.Items.OfType<MenuItem>().Select(Tool.Name));
        Assert.Equal(["Left Top"], moveTo.Items.OfType<MenuItem>().Where(item => item.IsChecked).Select(Tool.Name));
        await Tool.Close(rig);

        // Used, Maximize becomes Restore Size, and a window that does not show cannot be maximized or hidden.
        await Tool.Open(rig, ToolWindowIds.Explorer);
        await rig.Click(Tool.Item(rig, "Maximize")!);
        await Headless.Until(() => tools.Maximised, "the Explorer maximized");
        await Tool.Open(rig, ToolWindowIds.Explorer);
        Assert.Equal(["Always Select Opened File", "Explorer Settings…", "Move to", "Restore Size", "Reset Layout", "Hide"], Tool.Names(rig));
        await Tool.Close(rig);

        tools.Place(ToolWindowIds.Explorer, false);
        await rig.RightClick(tools.ButtonOf(ToolWindowIds.Explorer)!);
        await Headless.Until(() => Tool.Names(rig).Contains("Move to"), "the Explorer's stripe button's menu");
        Assert.Equal(["Always Select Opened File", "Explorer Settings…", "Move to", "Maximize", "Reset Layout"],Tool.Names(rig));
        Assert.False(Tool.Item(rig, "Maximize")!.IsEnabled);
        await Tool.Close(rig);

        // Hide, from the menu.
        tools.Place(ToolWindowIds.Explorer, true);
        await Headless.Until(() => rig.Find<PanelView>() is { } view && Math.Abs(view.Bounds.Width - tools.SideWidth) < 1
            && Math.Abs(rig.Of(view).Left - rig.Of(rig.Find<Stripe>()!).Right) < 1, "the Explorer to slide open");
        await Tool.Open(rig, ToolWindowIds.Explorer);
        await rig.Click(Tool.Item(rig, "Hide")!);
        await Headless.Until(() => !tools.IsShown(ToolWindowIds.Explorer), "the Explorer hidden");
    });

    [Fact]
    public Task Move_to_puts_the_window_and_its_button_in_the_place_and_keeps_the_sizes() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        ToolHost tools = rig.Window.Tools;
        double left = tools.SideWidth, right = tools.RightWidth, bottom = tools.BottomHeight;

        // The Explorer to Right Top, through the menu.
        await Tool.Open(rig, ToolWindowIds.Explorer);
        await rig.Click(Tool.Item(rig, "Move to")!);
        await Headless.Until(() => Tool.Item(rig, "Right Top") is { IsEffectivelyVisible: true }, "Move to's places");
        await rig.Click(Tool.Item(rig, "Right Top")!);
        await Headless.Until(() => tools.SpotOfWindow(ToolWindowIds.Explorer) == ToolSpot.RightTop, "the Explorer in the right side");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.True(tools.IsShown(ToolWindowIds.Explorer));
        Assert.True(rig.Of(rig.Find<ExplorerView>()!).Left > rig.Of(rig.Editor).Right);
        Assert.Same(rig.Window.RightStripe, tools.ButtonOf(ToolWindowIds.Explorer)!.FindAncestorOfType<Stripe>());
        Assert.Equal((left, right, bottom), (tools.SideWidth, tools.RightWidth, tools.BottomHeight));
        await Tool.Shots(rig, "moved-explorer-right");

        // Problems, which was at the foot, to Left Bottom: under the left side's upper window, with its own bar.
        tools.Move(ToolWindowIds.Explorer, ToolSpot.LeftTop);
        tools.Show(ToolWindowIds.Problems);
        tools.Show(ToolWindowIds.Explorer);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        tools.Move(ToolWindowIds.Problems, ToolSpot.LeftBottom);
        await Headless.Pass(TimeSpan.FromMilliseconds(150));
        Assert.True(tools.IsShown(ToolWindowIds.Problems));
        ProblemsView problems = rig.Find<ProblemsView>()!;
        Assert.True(rig.Of(problems).Top >= rig.Of(rig.Find<ExplorerView>()!).Bottom - 1);
        Assert.True(rig.Of(problems).Right <= rig.Of(rig.Editor).Left);
        Assert.NotNull(problems.Header);
        Assert.True(problems.Header!.IsEffectivelyVisible);
        Assert.False(Tool.PaneOf(rig, ToolWindowIds.Problems)!.Header.IsVisible);
        Assert.Equal((left, right, bottom), (tools.SideWidth, tools.RightWidth, tools.BottomHeight));
        // Its bar's parts that have no room in the narrow side go whole, none cut mid-word.
        ShrinkingRow parts = problems.Header.GetVisualDescendants().OfType<ShrinkingRow>()
            .First(row => row.Children.OfType<TextBlock>().Any(words => words.Text == "Problems"));
        Assert.All(parts.Children.Where(part => !ShrinkingRow.HasGone(part)), part =>
            Assert.True(rig.Of(part).Right <= rig.Of(parts).Right + 0.5, $"{part.GetType().Name} is cut at the side's edge"));
        await Tool.Shots(rig, "moved-problems-left");

        // And a side window at the foot, with the pane's header.
        tools.Move(ToolWindowIds.Problems, ToolSpot.BottomLeft);
        tools.Move(ToolWindowIds.Explorer, ToolSpot.BottomRight);
        await Headless.Pass(TimeSpan.FromMilliseconds(150));
        Assert.True(tools.IsShown(ToolWindowIds.Explorer));
        Assert.True(Tool.PaneOf(rig, ToolWindowIds.Explorer)!.Header.IsEffectivelyVisible);
        Assert.True(rig.Of(rig.Find<ExplorerView>()!).Left >= rig.Of(problems).Right);
    });

    [Fact]
    public Task A_window_moved_to_a_place_that_is_taken_takes_it_and_the_other_keeps_its_button() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        ToolHost tools = rig.Window.Tools;
        Assert.True(tools.IsShown(ToolWindowIds.Explorer));

        tools.Place(ToolWindowIds.Git, true);
        tools.Move(ToolWindowIds.Git, ToolSpot.LeftBottom);
        tools.Move(ToolWindowIds.Git, ToolSpot.LeftTop);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        Assert.True(tools.IsShown(ToolWindowIds.Git));
        Assert.False(tools.IsShown(ToolWindowIds.Explorer));
        Assert.NotNull(tools.ButtonOf(ToolWindowIds.Explorer));
        // Its button brings it back, in place of Source Control.
        await rig.Click(tools.ButtonOf(ToolWindowIds.Explorer)!);
        await Headless.Until(() => tools.IsShown(ToolWindowIds.Explorer) && !tools.IsShown(ToolWindowIds.Git), "the Explorer back");
    });

    [Fact]
    public Task Where_a_window_was_moved_is_kept_over_a_restart_and_a_theme_until_Reset_Layout() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        try
        {
            ToolHost tools = rig.Window.Tools;
            tools.Move(ToolWindowIds.Explorer, ToolSpot.BottomRight);
            tools.Place(ToolWindowIds.Terminal, true);
            tools.Move(ToolWindowIds.Terminal, ToolSpot.LeftBottom);
            await Headless.Pass(TimeSpan.FromMilliseconds(100));

            await rig.Reopen(keepSession: true);
            tools = rig.Window.Tools;
            Assert.Equal(ToolSpot.BottomRight, tools.SpotOfWindow(ToolWindowIds.Explorer));
            Assert.Equal(ToolSpot.LeftBottom, tools.SpotOfWindow(ToolWindowIds.Terminal));
            // The terminal was put where it stood without what it does when it comes, which takes the keys.
            Assert.True(tools.IsShown(ToolWindowIds.Terminal));

            // Another theme, which puts the Explorer at the left top: the move stands.
            rig.Window.ChooseTheme("Ledger");
            await Headless.Pass(TimeSpan.FromMilliseconds(200));
            Assert.Equal(ToolSpot.BottomRight, tools.SpotOfWindow(ToolWindowIds.Explorer));

            // Reset Layout, from the menu: the theme's places.
            tools.Show(ToolWindowIds.Explorer);
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            await Tool.Open(rig, ToolWindowIds.Explorer);
            await rig.Click(Tool.Item(rig, "Reset Layout")!);
            await Headless.Until(() => tools.SpotOfWindow(ToolWindowIds.Explorer) == ToolSpot.LeftTop, "the theme's place");
            Assert.Equal(ToolSpot.BottomLeft, tools.SpotOfWindow(ToolWindowIds.Terminal));
            Assert.Empty(tools.Moved);
        }
        finally
        {
            rig.Window.ChooseTheme("Passenger");
        }
    });

    [Fact]
    public Task A_double_click_on_a_header_maximizes_its_area_and_another_restores_it_in_any_place() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        ToolHost tools = rig.Window.Tools;

        // The left side.
        ToolPane explorer = Tool.PaneOf(rig, ToolWindowIds.Explorer)!;
        double was = explorer.Bounds.Width;
        await rig.DoubleClick(explorer.Header, rig.Of(explorer.Header).TopLeft + new Avalonia.Point(20, 12));
        await Headless.Until(() => explorer.Bounds.Width > was + 100, "the left side widened");
        Assert.True(tools.Maximised);
        // The session never keeps the size it was maximized to.
        Assert.Equal(was, tools.SideWidth);
        await Tool.Shots(rig, "maximized-explorer");
        await rig.DoubleClick(explorer.Header, rig.Of(explorer.Header).TopLeft + new Avalonia.Point(20, 12));
        await Headless.Until(() => Math.Abs(explorer.Bounds.Width - was) < 1, "the left side back");
        Assert.False(tools.Maximised);

        // The right side.
        tools.Move(ToolWindowIds.Explorer, ToolSpot.RightTop);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        explorer = Tool.PaneOf(rig, ToolWindowIds.Explorer)!;
        double right = tools.RightWidth;
        double wasRight = explorer.Bounds.Width;
        await rig.DoubleClick(explorer.Header, rig.Of(explorer.Header).TopLeft + new Avalonia.Point(20, 12));
        await Headless.Until(() => explorer.Bounds.Width > wasRight + 100, "the right side widened");
        Assert.Equal(right, tools.RightWidth);
        await rig.DoubleClick(explorer.Header, rig.Of(explorer.Header).TopLeft + new Avalonia.Point(20, 12));
        await Headless.Until(() => Math.Abs(explorer.Bounds.Width - wasRight) < 1, "the right side back");

        // The bottom panel, from its own bar.
        tools.Show(ToolWindowIds.Problems);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        ProblemsView problems = rig.Find<ProblemsView>()!;
        ToolPane pane = Tool.PaneOf(rig, ToolWindowIds.Problems)!;
        double height = tools.BottomHeight;
        double wasHigh = pane.Bounds.Height;
        await rig.DoubleClick(problems.Header!, rig.Of(problems.Header!).TopLeft + new Avalonia.Point(20, 12));
        await Headless.Until(() => pane.Bounds.Height > wasHigh + 100, "the bottom panel made taller");
        Assert.Equal(height, tools.BottomHeight);
        await rig.DoubleClick(problems.Header!, rig.Of(problems.Header!).TopLeft + new Avalonia.Point(20, 12));
        await Headless.Until(() => Math.Abs(pane.Bounds.Height - wasHigh) < 1, "the bottom panel back");

        // Hiding a maximized window gives its size back first.
        await rig.DoubleClick(problems.Header!, rig.Of(problems.Header!).TopLeft + new Avalonia.Point(20, 12));
        await Headless.Until(() => pane.Bounds.Height > wasHigh + 100, "the bottom panel made taller again");
        tools.Toggle(ToolWindowIds.Problems);
        Assert.Equal(height, tools.BottomHeight);
        Assert.False(tools.Maximised);
    });

    [Fact]
    public Task Source_Controls_menu_is_its_Options_with_Pull_Push_Fetch_and_Stash() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        Git(rig, "init", "-q");
        Git(rig, "config", "core.autocrlf", "false");
        Git(rig, "add", "a.txt");
        Git(rig, "-c", "user.name=Test", "-c", "user.email=test@example.invalid", "-c", "commit.gpgsign=false", "commit", "-q", "-m", "first");
        File.WriteAllText(rig.PathOf("a.txt"), "changed\n");
        await rig.Press(PhysicalKey.G, RawInputModifiers.Control | RawInputModifiers.Shift);
        ToolHeader header = Tool.Header(rig, ToolWindowIds.Git);
        await Headless.Until(() => header.IsEffectivelyVisible && Tool.Buttons(rig, header).Count > 0 && rig.Find<PanelView>() is Nibbles.App.SourceControl.GitPanel { Status: not null, HasChanges: true }, "Source Control to read the repository");

        // No more-actions button of its own: its header has Refresh, which is for both its tabs, then ⋮ and Hide.
        Assert.Equal(["Refresh", "Options", "Hide"], Tool.Buttons(rig, header).Select(Tool.Name));
        await rig.Click(Tool.Buttons(rig, header)[1]);
        await Headless.Until(() => Tool.Names(rig).Contains("Move to"), "Source Control's Options");
        Assert.Equal(["Pull", "Push", "Fetch", "Stash Changes…", "Move to", "Maximize", "Reset Layout", "Hide"], Tool.Names(rig));
        Assert.True(Tool.Item(rig, "Stash Changes…")!.IsEnabled);
        await Tool.Shots(rig, "options-source-control");
        await Tool.Close(rig);
    });

    [Fact]
    public Task Source_Control_has_nothing_of_its_own_in_Options_without_a_repository() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        rig.Window.Tools.Show(ToolWindowIds.Git);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        await Tool.Open(rig, ToolWindowIds.Git);

        Assert.Equal(["Move to", "Maximize", "Reset Layout", "Hide"], Tool.Names(rig));
    });

    [Fact]
    public Task The_window_that_has_the_keys_shows_the_mark_on_its_header_and_no_other_does() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        ToolHost tools = rig.Window.Tools;
        // The editor has the keys: no header shows it.
        Assert.Empty(Tool.Marked(rig));

        rig.Find<ExplorerView>()!.Filter.Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Equal([ToolWindowIds.Explorer], Tool.Marked(rig));
        await Tool.Shots(rig, "focus-mark-explorer");

        rig.Editor.Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Empty(Tool.Marked(rig));

        // The keys in a bottom window, whose header is its own.
        tools.Show(ToolWindowIds.Problems);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Find<ProblemsView>()!.GetVisualDescendants().OfType<Control>().First(control => control.Focusable && control.IsEffectivelyVisible).Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Equal([ToolWindowIds.Problems], Tool.Marked(rig));
        await Tool.Shots(rig, "focus-mark-problems");

        // The terminal, which takes the keys as it comes.
        tools.Show(ToolWindowIds.Terminal);
        await Headless.Until(() => Tool.Marked(rig) is [ToolWindowIds.Terminal], "the terminal's mark");
        await Tool.Shots(rig, "focus-mark-terminal");
    });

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

/// <summary>What the tests that look at a tool window's header and its menu share.</summary>
internal static class Tool
{
    public static string Name(Control control) => AutomationProperties.GetName(control) ?? string.Empty;

    /// <summary>The pane that shows a window.</summary>
    public static ToolPane? PaneOf(Rig rig, string id) => rig.Window.GetVisualDescendants().OfType<ToolPane>()
        .FirstOrDefault(pane => pane.Window?.Id == id && pane.IsEffectivelyVisible);

    /// <summary>The header a window shows: a bottom window's own, else its pane's.</summary>
    public static ToolHeader Header(Rig rig, string id) =>
        rig.Window.Tools[id].View is BottomView { Header: { } own } ? own : (PaneOf(rig, id) ?? throw new InvalidOperationException($"No pane shows {id}.")).Header;

    /// <summary>A header's buttons that show, from the left.</summary>
    public static List<Button> Buttons(Rig rig, ToolHeader header) =>
        [.. header.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible).OrderBy(button => rig.Of(button).Left)];

    /// <summary>The items of the menu that is open, from the top.</summary>
    public static List<string> Names(Rig rig) => [.. rig.Window.GetVisualDescendants().OfType<MenuItem>()
        .Where(item => item.IsEffectivelyVisible && item.Parent is not MenuItem).Select(Name)];

    public static MenuItem? Item(Rig rig, string name) => rig.Window.GetVisualDescendants().OfType<MenuItem>()
        .FirstOrDefault(item => item.IsEffectivelyVisible && Name(item) == name);

    /// <summary>Opens a window's Options from its header's ⋮.</summary>
    public static async Task Open(Rig rig, string id)
    {
        await rig.Click(Buttons(rig, Header(rig, id))[^2]);
        await Headless.Until(() => Names(rig).Contains("Move to"), $"{id}'s Options");
    }

    /// <summary>The window as it is drawn, dark and then light, kept to be looked at (the Passenger theme).</summary>
    public static async Task Shots(Rig rig, string name)
    {
        foreach ((string suffix, Avalonia.Styling.ThemeVariant variant) in new[] { ("dark", Avalonia.Styling.ThemeVariant.Dark), ("light", Avalonia.Styling.ThemeVariant.Light) })
        {
            rig.Window.RequestedThemeVariant = variant;
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            rig.Shot($"{name}-{suffix}");
        }
    }

    /// <summary>Closes the menu that is open.</summary>
    public static async Task Close(Rig rig)
    {
        await rig.Press(PhysicalKey.Escape);
        await Headless.Until(() => Names(rig).Count == 0, "the menu to close");
    }

    /// <summary>The windows whose header shows the mark of the window that has the keys.</summary>
    public static List<string> Marked(Rig rig) => [.. rig.Window.Tools.All
        .Where(window => rig.Window.Tools.IsShown(window.Id) && Header(rig, window.Id) is { IsEffectivelyVisible: true } header
            && header.Children.OfType<ChosenMark>().Single().IsVisible)
        .Select(window => window.Id)];
}
