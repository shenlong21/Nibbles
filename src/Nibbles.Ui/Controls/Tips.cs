using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Nibbles.Ui;

/// <summary>The tip of a button that does something: its name, and the keys that do the same, as a chip beside it
/// ("Settings  Ctrl+,"). The keys come from the App's <c>Shortcuts</c>, so a tip never names keys the menu does not. The name
/// is also what a screen reader says.</summary>
public static class Tips
{
    public static void Set(Control control, string name, string? keys = null)
    {
        AutomationProperties.SetName(control, name);
        ToolTip.SetTip(control, keys is null ? name : Content(name, keys));
    }

    private static StackPanel Content(string name, string keys) => new()
    {
        Orientation = Orientation.Horizontal,
        Spacing = Gaps.Normal,
        Children =
        {
            new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center },
            Chip(keys),
        },
    };

    /// <summary>A key chip: keys in a small box, as the welcome screen and the tips show them.</summary>
    public static Border Chip(string keys)
    {
        Border chip = new()
        {
            CornerRadius = Radii.Small,
            Padding = Insets.Chip,
            BorderThickness = Hairlines.Round,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = keys, FontSize = TextSizes.Small, Opacity = Fades.Soft },
        };
        chip.Classes.Add(StyleClasses.KeyChip);
        return chip;
    }
}
