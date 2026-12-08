using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Nibbles.App.Docking;
using Nibbles.App.Problems;
using Nibbles.App.Terminals;
using Nibbles.Core.State;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>A theme arranging the window.</summary>
public sealed class ThemeLayoutTests
{
    [Fact]
    public Task A_theme_moves_the_tool_windows_and_the_tabs_and_the_default_puts_them_back() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.md", "# One\n");
        try
        {
            ListBox tabs = rig.Window.GetVisualDescendants().OfType<ListBox>().First(list => list.Classes.Contains(StyleClasses.Tabs));
            // A side with no window takes no room, its splitter's included.
            Assert.Equal(rig.Window.Bounds.Width, rig.Of(rig.Editor).Right);

            // Orbit: the explorer on the right, the tabs in a column at the left.
            rig.Window.ChooseTheme("Orbit");
            await Headless.Until(() => Pane(rig, "Explorer") is { } pane && rig.Of(pane).Left > rig.Window.Width / 2, "the explorer at the right");
            await Headless.Until(() => tabs.Bounds.Height > tabs.Bounds.Width, "the tabs in a column");
            rig.Shot("layout-orbit");

            // Ledger: the structure under the explorer, the problems open at the foot, the windows named.
            rig.Window.ChooseTheme("Ledger");
            await Headless.Until(() => Pane(rig, "Structure") is { } lower && Pane(rig, "Explorer") is { } upper
                && rig.Of(lower).Top >= rig.Of(upper).Bottom && rig.Find<ProblemsView>() is { Bounds.Height: > 0 }, "Ledger's windows");
            Assert.Contains(rig.Find<Stripe>()!.GetVisualDescendants().OfType<TextBlock>(), name => name.Text == "Explorer");
            rig.Shot("layout-ledger");

            // Cubicle: two sides at once.
            rig.Window.ChooseTheme("Cubicle");
            await Headless.Until(() => Pane(rig, "Explorer") is { } pane && rig.Of(pane).Left > rig.Window.Width / 2, "Cubicle's explorer");
            rig.Shot("layout-cubicle");

            // Slate: the terminal and the problems side by side at the foot, the keys left with the editor.
            rig.Window.ChooseTheme("Slate");
            await Headless.Until(() => rig.Find<TerminalPanel>() is { IsEffectivelyVisible: true } terminal && rig.Find<ProblemsView>() is { } problems
                && problems.IsEffectivelyVisible && rig.Of(problems).Left >= rig.Of(terminal).Right, "the terminal beside the problems");
            Assert.True(rig.Editor.IsKeyboardFocusWithin);
            rig.Shot("layout-slate");
            // In half the panel nothing in the bar draws over anything else.
            ProblemsView half = rig.Find<ProblemsView>()!;
            Assert.True(half.GetVisualDescendants().OfType<TextBlock>().First(words => words.Text == "Problems").Bounds.Width > 0);
            Rect tab = rig.Of(half.GetVisualDescendants().OfType<TextBlock>().First(words => words.Text == "Open Files"));
            foreach (Control end in half.GetVisualDescendants().OfType<Control>()
                .Where(each => each is TextBox or ToggleButton && each.Opacity > 0 && each.GetVisualAncestors().All(over => over.Opacity > 0))
                .Where(each => each.Bounds.Width > 0 && !each.GetVisualDescendants().OfType<TextBlock>().Any(words => words.Text is "Open Files" or "Current File")))
            {
                Assert.True(rig.Of(end).Left >= tab.Right, $"{end.GetType().Name} over the tabs");
            }

            rig.Window.ChooseTheme("Passenger");
            await Headless.Until(() => Pane(rig, "Explorer") is { } pane && rig.Of(pane).Left < rig.Window.Width / 4
                && tabs.Bounds.Width > tabs.Bounds.Height, "the window as it was");
            Assert.DoesNotContain(rig.Find<Stripe>()!.GetVisualDescendants().OfType<TextBlock>(), name => name.Text == "Explorer");
        }
        finally
        {
            rig.Window.ChooseTheme("Passenger");
        }
    });

    [Fact]
    public Task The_side_windows_left_open_come_back_and_no_others() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.md", "# One");
        try
        {
            rig.Window.ChooseTheme("Ledger");
            rig.Window.Restore(new Session { Layout = new WindowLayout(Open: ["structure"]) });
            await Headless.Until(() => Pane(rig, "Structure") is not null && Pane(rig, "Explorer") is null, "the structure alone");
        }
        finally
        {
            rig.Window.ChooseTheme("Passenger");
        }
    });

    private static ToolPane? Pane(Rig rig, string title) => rig.Window.GetVisualDescendants().OfType<ToolPane>()
        .FirstOrDefault(pane => pane.IsEffectivelyVisible && pane.Window?.Title == title && pane.Bounds.Width > 0);
}
