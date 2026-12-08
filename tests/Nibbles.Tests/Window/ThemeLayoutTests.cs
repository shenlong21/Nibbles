using Avalonia.Controls;
using Avalonia.VisualTree;
using Nibbles.App.Docking;
using Nibbles.App.Problems;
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

    private static ToolPane? Pane(Rig rig, string title) => rig.Window.GetVisualDescendants().OfType<ToolPane>()
        .FirstOrDefault(pane => pane.IsEffectivelyVisible && pane.Window?.Title == title && pane.Bounds.Width > 0);
}
