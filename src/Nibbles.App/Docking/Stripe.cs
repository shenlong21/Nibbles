using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Nibbles.App.Docking;

/// <summary>A stripe of tool window buttons down an edge of the window, as Passenger's: the side's windows at its
/// top (an upper group, then, under a rule, a lower one), the bottom panel's at its foot. A button shows or hides its window,
/// and stands pressed while its window shows.</summary>
internal sealed class Stripe : Border
{
    private readonly StackPanel upper = new() { Spacing = Gaps.Tight };
    private readonly StackPanel lower = new() { Spacing = Gaps.Tight };
    // Wide apart and drawn plainly, so the upper and lower windows read as two places, not one list.
    private readonly Border rule = new()
    {
        Height = Hairlines.Width,
        Width = Sizes.StripeRule,
        Margin = new Thickness(0, Gaps.Wide),
        HorizontalAlignment = HorizontalAlignment.Center,
        IsVisible = false,
    };
    private readonly StackPanel bottom = new() { Spacing = Gaps.Tight, VerticalAlignment = VerticalAlignment.Bottom };
    private readonly Dictionary<string, Button> buttons = [];

    public Stripe()
    {
        Width = Sizes.StripeBar;
        this[!BackgroundProperty] = this.GetResourceObservable(BrushKeys.Frame).ToBinding();
        rule[!BackgroundProperty] = rule.GetResourceObservable(BrushKeys.BorderLine).ToBinding();
        StackPanel side = new() { Children = { upper, rule, lower } };
        Child = new Panel { Margin = Insets.StripeBar, Children = { side, bottom } };
    }

    public bool Empty => buttons.Count == 0;

    public void Clear()
    {
        buttons.Clear();
        upper.Children.Clear();
        lower.Children.Clear();
        rule.IsVisible = false;
        bottom.Children.Clear();
    }

    /// <summary>Puts the window's button in the stripe's upper or lower group, or its foot (a bottom place's), an icon or its name written
    /// down the stripe; a click on it runs <paramref name="pressed"/>, and a right click <paramref name="options"/> with the
    /// button, to open the window's Options menu.</summary>
    public Button Add(ToolWindow window, StripeGroup group, Action pressed, bool named, Action<Control> options)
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
        (group switch { StripeGroup.Upper => upper, StripeGroup.Lower => lower, _ => bottom }).Children.Add(button);
        // The rule stands between the groups only while both have a window.
        rule.IsVisible = upper.Children.Count > 0 && lower.Children.Count > 0;
        return button;
    }

    /// <summary>A window's button, to be pointed at.</summary>
    public Button? ButtonOf(string id) => buttons.GetValueOrDefault(id);

    /// <summary>Shows the window's button pressed, or not.</summary>
    public void Press(string id, bool pressed) => buttons.GetValueOrDefault(id)?.Classes.Set(StyleClasses.Active, pressed);
}

/// <summary>Where on a stripe a window's button stands.</summary>
internal enum StripeGroup
{
    /// <summary>The side's top windows.</summary>
    Upper,

    /// <summary>The side's bottom windows, under a rule.</summary>
    Lower,

    /// <summary>The bottom panel's windows, at the stripe's foot.</summary>
    Foot,
}
