using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;

namespace Nibbles.Ui;

/// <summary>A search's options, each an icon's toggle beside its field, in the one look (<c>ToggleButton.option</c>: the
/// accent's ground while on), each with its keys, which its tip names and whatever holds the field hears
/// (<see cref="Hear"/>).</summary>
public static class OptionToggles
{
    /// <summary>An option: its name, its icon (none for a regular expression, whose mark is <c>.*</c> in the code's
    /// typeface), and its keys as the App's shortcuts write them ("Alt+C").</summary>
    public sealed record Option(string Name, string? Icon, string Keys)
    {
        /// <summary>The keys, as a press is matched against them.</summary>
        public KeyGesture Gesture { get; } = KeyGesture.Parse(Keys);
    }

    public static ToggleButton Of(Option option)
    {
        ToggleButton toggle = new() { Classes = { StyleClasses.Option }, Focusable = false };
        if (option.Icon is { } icon)
        {
            toggle.Content = new PathIcon { Data = Icons.Get(icon) };
        }
        else
        {
            TextBlock mark = new() { Text = ".*", FontSize = TextSizes.Caption };
            mark.Bind(TextBlock.FontFamilyProperty, mark.GetResourceObservable(ResourceKeys.CodeFont));
            toggle.Content = mark;
        }
        Tips.Set(toggle, option.Name, option.Keys);
        return toggle;
    }

    /// <summary>Turns over the toggle whose option's keys a press is, the press handled; false for any other press.</summary>
    public static bool Hear(KeyEventArgs e, params ReadOnlySpan<(Option Option, ToggleButton Toggle)> options)
    {
        foreach ((Option option, ToggleButton toggle) in options)
        {
            if (option.Gesture.Matches(e) && toggle.IsEffectivelyEnabled)
            {
                toggle.IsChecked = toggle.IsChecked != true;
                e.Handled = true;
                return true;
            }
        }
        return false;
    }
}
