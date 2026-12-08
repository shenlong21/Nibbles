using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Nibbles.App.Docking;

/// <summary>The stripe of tool window buttons down the window's left edge, as Passenger's: the side panel's windows at its
/// top, the bottom panel's at its foot. A button shows or hides its window, and stands pressed while its window shows.</summary>
internal sealed class Stripe : Border
{
    private readonly StackPanel side = new() { Spacing = Gaps.Tight };
    private readonly StackPanel bottom = new() { Spacing = Gaps.Tight, VerticalAlignment = VerticalAlignment.Bottom };
    private readonly Dictionary<string, Button> buttons = [];

    public Stripe()
    {
        Width = Sizes.StripeBar;
        this[!BackgroundProperty] = this.GetResourceObservable(BrushKeys.Frame).ToBinding();
        Child = new Panel { Margin = Insets.StripeBar, Children = { side, bottom } };
    }

    /// <summary>Puts the window's button in its place's group; a click on it runs <paramref name="pressed"/>.</summary>
    public Button Add(ToolWindow window, Action pressed)
    {
        Button button = ToolButtons.Stripe(window.Icon, window.Title, pressed, window.Keys);
        buttons[window.Id] = button;
        (window.Place == ToolPlace.Side ? side : bottom).Children.Add(button);
        return button;
    }

    /// <summary>Shows the window's button pressed, or not.</summary>
    public void Press(string id, bool pressed) => buttons[id].Classes.Set(StyleClasses.Active, pressed);
}
