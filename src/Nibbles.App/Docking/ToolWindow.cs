using Avalonia.Controls;

namespace Nibbles.App.Docking;

/// <summary>Where a tool window stands: in the side panel, one at a time, or in the panel under the editor.</summary>
internal enum ToolPlace
{
    Side,
    Bottom,
}

/// <summary>A tool window (the Explorer, Source Control, Connections, the Terminal), declared once, as Passenger's: its id,
/// its name on its header and its stripe button, its icon, its view, and where it stands. The <see cref="ToolHost"/> makes
/// the rest from it: its stripe button with its tip and keys, its pane's header with its buttons, showing and hiding it.
/// A side window's view is shown in the side panel's <see cref="ToolPane"/>; a bottom one's panel is its own controller's,
/// which <see cref="Toggle"/> asks and which presses its stripe button while it shows.</summary>
internal sealed class ToolWindow(string id, string title, string icon, ToolPlace place)
{
    public string Id { get; } = id;

    /// <summary>Its name on its pane's header and its stripe button's tip.</summary>
    public string Title { get; } = title;

    /// <summary>The icon key of its stripe button.</summary>
    public string Icon { get; } = icon;

    public ToolPlace Place { get; } = place;

    /// <summary>The keys that show it, named on its stripe button's tip.</summary>
    public string? Keys { get; init; }

    /// <summary>A side window's view.</summary>
    public Control? View { get; init; }

    /// <summary>The buttons at its header's end (made by ToolButtons), if any.</summary>
    public Control? HeaderActions { get; init; }

    /// <summary>What it does each time it comes into view (reads the repository again, lists the connections).</summary>
    public Action? Shown { get; init; }

    /// <summary>A bottom window's showing or hiding, which its own controller does.</summary>
    public Action? Toggle { get; init; }
}
