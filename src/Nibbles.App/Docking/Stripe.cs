using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Nibbles.App.Docking;

/// <summary>A stripe of tool window buttons down an edge of the window, as Passenger's: the side's windows at its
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

    public bool Empty => buttons.Count == 0;

    public void Clear()
    {
        buttons.Clear();
        side.Children.Clear();
        bottom.Children.Clear();
    }

    /// <summary>Puts the window's button in its place's group, an icon or its name written down the stripe; a click on it runs
    /// <paramref name="pressed"/>.</summary>
    public Button Add(ToolWindow window, Action pressed, bool named)
    {
        Button button = named
            ? ToolButtons.StripeNamed(window.Title, pressed, window.Keys)
            : ToolButtons.Stripe(window.Icon, window.Title, pressed, window.Keys);
        buttons[window.Id] = button;
        (window.Place == ToolPlace.Side ? side : bottom).Children.Add(button);
        return button;
    }

    /// <summary>Shows the window's button pressed, or not.</summary>
    public void Press(string id, bool pressed) => buttons.GetValueOrDefault(id)?.Classes.Set(StyleClasses.Active, pressed);
}
