using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.App.Preferences;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The bar of the editor's tabs takes room only while a tab is open, wherever the settings put it.</summary>
public sealed class TabStripTests
{
    [Theory]
    [InlineData("Top")]
    [InlineData("Left")]
    [InlineData("Right")]
    public Task It_shows_only_while_a_tab_is_open(string place) => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        Settings settings = rig.Window.Held;
        try
        {
            settings.Change(Declared.EditorTabs, place);
            Border strip = rig.Window.GetVisualDescendants().OfType<Border>().First(border => border.Name == "TabStrip");
            Control area = strip.FindAncestorOfType<DockPanel>()!;
            Control welcome = rig.Window.GetVisualDescendants().OfType<Control>().First(control => control.Name == "Empty");
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            rig.Shot($"tabs-none-{place.ToLowerInvariant()}");
            Assert.False(strip.IsVisible);
            Assert.Equal(area.Bounds.Width, welcome.Bounds.Width);

            await rig.Press(PhysicalKey.N, RawInputModifiers.Control);
            await Headless.Until(() => strip is { IsVisible: true, Bounds.Width: > 0, Bounds.Height: > 0 }, "the bar with its tab");
            rig.Shot($"tabs-one-{place.ToLowerInvariant()}");

            await rig.Press(PhysicalKey.W, RawInputModifiers.Control);
            await Headless.Until(() => !strip.IsVisible && welcome.IsVisible, "the bar to go with its last tab");
        }
        finally
        {
            settings.Reset(Declared.EditorTabs);
        }
    });
}
