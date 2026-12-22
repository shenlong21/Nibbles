using Avalonia.Controls;
using Nibbles.Core.Features;

namespace Nibbles.App.Docking;

/// <summary>The kind of a tool window's view, which also says where it first stands (the side's top, or the bottom panel's
/// left). It can stand in any of the six places (<see cref="Nibbles.Core.Theming.ToolSpot"/>).</summary>
internal enum ToolPlace
{
    Side,
    Bottom,
}

/// <summary>A tool window (the Explorer, Source Control, Connections, the Terminal), declared once, as Passenger's: its id,
/// its name on its header and its stripe button, its icon, its view, and where it stands. The <see cref="ToolHost"/> makes
/// the rest from it: its stripe button with its tip and keys, its pane's header with its buttons, showing and hiding it.
/// A side window's view is shown in the side panel's <see cref="ToolPane"/> under the header the pane makes; a bottom one's
/// in the panel under the editor, one at a time, its view drawing its own bar.</summary>
internal sealed class ToolWindow(string id, string title, string icon, ToolPlace place)
{
    public string Id { get; } = id;

    /// <summary>Its name on its pane's header and its stripe button's tip.</summary>
    public string Title { get; } = title;

    /// <summary>The icon key of its stripe button.</summary>
    public string Icon { get; } = icon;

    public ToolPlace Place { get; } = place;

    /// <summary>The feature it belongs to, if that can be turned off; with it off the window has no button and never shows.</summary>
    public Feature? Feature { get; init; }

    /// <summary>Whether it is there to be shown at all.</summary>
    public bool Offered => Feature is not { IsOn: false };

    /// <summary>Where it stands when neither the person's move nor the theme says; none is the first place of its kind
    /// (the side's top, or the bottom panel's left).</summary>
    public ToolSpot? Spot { get; init; }

    /// <summary>The keys that show it, named on its stripe button's tip.</summary>
    public string? Keys { get; init; }

    /// <summary>Its view.</summary>
    public Control? View { get; init; }

    /// <summary>The buttons at a side window's header's end (made by ToolButtons), if any.</summary>
    public Control? HeaderActions { get; init; }

    /// <summary>The window's own items at the head of its Options menu (a separator where one is null), asked each time the
    /// menu opens; none while the list is empty.</summary>
    public Func<IReadOnlyList<Control?>>? Options { get; init; }

    /// <summary>What it does each time its button or its keys bring it into view (reads the repository again, lists the
    /// connections, gives a terminal the keys).</summary>
    public Action? Shown { get; init; }

    /// <summary>What it does when its button or its keys put it away (gives the editor the keys back).</summary>
    public Action? Hidden { get; init; }
}
