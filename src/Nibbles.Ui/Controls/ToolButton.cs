using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Nibbles.Ui;

/// <summary>An icon button with a tip, and a count beside the icon where there is one.</summary>
public sealed class ToolButton : Button
{
    private readonly TextBlock count = new() { Classes = { StyleClasses.Small }, VerticalAlignment = VerticalAlignment.Center, IsVisible = false };

    public ToolButton(string icon, string tip)
    {
        Classes.Add(StyleClasses.Flat);
        Classes.Add(StyleClasses.Tool);
        // As wide as the icon's square, wider where a count stands beside the icon.
        Width = double.NaN;
        MinWidth = Sizes.Control;
        Padding = new Thickness(Gaps.Small, 0);
        Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Gaps.Tight,
            Children = { new PathIcon { Data = Icons.Get(icon), Width = Sizes.Icon, Height = Sizes.Icon }, count },
        };
        ToolTip.SetTip(this, tip);
        // The tip is the button's only words, for a screen reader too.
        Avalonia.Automation.AutomationProperties.SetName(this, tip);
    }

    protected override Type StyleKeyOverride => typeof(Button);

    public int Count
    {
        set
        {
            count.Text = value.ToString(System.Globalization.CultureInfo.CurrentCulture);
            count.IsVisible = value > 0;
        }
    }
}
