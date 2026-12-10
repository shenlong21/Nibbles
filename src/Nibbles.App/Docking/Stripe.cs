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

    /// <summary>Puts the window's button in the stripe's top group, or its foot (a bottom place's), an icon or its name written
    /// down the stripe; a click on it runs <paramref name="pressed"/>, and a right click <paramref name="options"/> with the
    /// button, to open the window's Options menu.</summary>
    public Button Add(ToolWindow window, bool atFoot, Action pressed, bool named, Action<Control> options)
    {
        Button button = named
            ? ToolButtons.StripeNamed(window.Title, pressed, window.Keys)
            : ToolButtons.Stripe(window.Icon, window.Title, pressed, window.Keys);
        button.ContextRequested += (_, e) =>
        {
            e.Handled = true;
            options(button);
        };
        buttons[window.Id] = button;
        (atFoot ? bottom : side).Children.Add(button);
        return button;
    }

    /// <summary>A window's button, to be pointed at.</summary>
    public Button? ButtonOf(string id) => buttons.GetValueOrDefault(id);

    /// <summary>Shows the window's button pressed, or not.</summary>
    public void Press(string id, bool pressed) => buttons.GetValueOrDefault(id)?.Classes.Set(StyleClasses.Active, pressed);
}
