using Avalonia.Automation;
using Avalonia.Controls;

namespace Nibbles.Ui;

/// <summary>Every tip, set here. A control's that does something (<see cref="Set"/>): its name, and the keys that do the
/// same after it as Passenger's tips have them ("Settings (Ctrl+,)"), the keys from the App's <c>Shortcuts</c> so a tip never
/// names keys the menu does not; the name is also what a screen reader says. And the words a tip shows of a thing, a file's
/// whole path or a problem (<see cref="Text"/>), which name nothing. A rule test fails a tip set anywhere else.</summary>
public static class Tips
{
    public static void Set(Control control, string name, string? keys = null)
    {
        AutomationProperties.SetName(control, name);
        ToolTip.SetTip(control, Named(name, keys));
    }

    /// <summary>The tip of a control that is greyed out, which says why: its name and keys, then the reason
    /// ("Back (Alt+Left): nowhere to go back to"). A screen reader says the name alone.</summary>
    public static void Greyed(Control control, string name, string? keys, string reason)
    {
        AutomationProperties.SetName(control, name);
        ToolTip.SetTip(control, $"{Named(name, keys)}: {reason}");
    }

    /// <summary>A tip of words about what the control shows, none where <paramref name="text"/> is null.</summary>
    public static void Text(Control control, string? text) => ToolTip.SetTip(control, text);

    /// <summary>A tip of the whole of <paramref name="words"/> on what holds them, only while they are shortened to an
    /// ellipsis. Asked again after each layout, which is when they shorten.</summary>
    public static void WhileShortened(Control control, TextBlock words) =>
        Text(control, words.TextLayout.TextLines.Any(line => line.HasCollapsed) ? words.Text : null);

    /// <summary>A name and its keys as a tip says them.</summary>
    public static string Named(string name, string? keys) => keys is null ? name : $"{name} ({keys})";
}
