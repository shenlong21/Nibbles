using Avalonia;
using Avalonia.Controls;

namespace Nibbles.App.Docking;

/// <summary>The stripe of tool window buttons down the window's left edge, as Passenger's: the side panel's windows at its
/// top, a rule, then the bottom panel's. A button shows or hides its window, and stands pressed while its window shows.</summary>
internal sealed class Stripe : Border
{
    private readonly StackPanel side = new();
    private readonly StackPanel bottom = new();
    private readonly Border rule = new() { Height = Hairlines.Width, Margin = Insets.StripeRule, IsVisible = false };
    private readonly Dictionary<string, Button> buttons = [];

    public Stripe()
    {
        Width = Sizes.StripeBar;
        this[!BackgroundProperty] = this.GetResourceObservable(BrushKeys.Frame).ToBinding();
        rule[!Border.BackgroundProperty] = rule.GetResourceObservable(BrushKeys.PopupBorder).ToBinding();
        Child = new StackPanel { Children = { side, rule, bottom } };
    }

    /// <summary>Puts the window's button in its place's group; a click on it runs <paramref name="pressed"/>.</summary>
    public Button Add(ToolWindow window, Action pressed)
    {
        Button button = ToolButtons.Stripe(window.Icon, window.Title, pressed, window.Keys);
        buttons[window.Id] = button;
        (window.Place == ToolPlace.Side ? side : bottom).Children.Add(button);
        rule.IsVisible = side.Children.Count > 0 && bottom.Children.Count > 0;
        return button;
    }

    public Button this[string id] => buttons[id];

    /// <summary>Shows the window's button pressed, or not.</summary>
    public void Press(string id, bool pressed) => buttons[id].Classes.Set(StyleClasses.Active, pressed);
}
