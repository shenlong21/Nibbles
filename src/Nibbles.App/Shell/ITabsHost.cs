using Avalonia.Controls;
using Nibbles.App.ServerFiles;
using Nibbles.App.Terminals;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>What the tab bar asks of the window around it.</summary>
internal interface ITabsHost
{
    /// <summary>The window a dialog belongs to.</summary>
    Window Owner { get; }

    /// <summary>The folder an untitled file belongs to; null on a window with none of its own, which has a place of its own.</summary>
    string? UntitledPlace { get; }

    /// <summary>Why the window has no untitled files, making none and bringing none back; null where it has them.</summary>
    string? NoUntitled { get; }

    /// <summary>Whether another window has a file open.</summary>
    bool HeldElsewhere(string path);

    /// <summary>The editor's text size, which a new editor takes.</summary>
    double FontSize { get; }

    /// <summary>Hooks a new editor to the window before it joins the tab bar: its caret, its problems, running it.</summary>
    void Configure(EditorTab tab);

    /// <summary>A new editor has joined the tab bar: its language server is started.</summary>
    void Opened(EditorTab tab);

    /// <summary>An editor has left the tab bar (closed, or the folder changed): what watches it lets it go.</summary>
    void Closed(EditorTab tab);

    /// <summary>The servers' files: a remote tab is closed, saved and let go through it, a page is let go through it.</summary>
    ServerFilesController Server { get; }

    /// <summary>Ends the shell of a terminal tab that was closed.</summary>
    void EndTerminal(TerminalHandle handle);

    /// <summary>Shows the tab in front again, after the tabs changed.</summary>
    void ShowActive();

    /// <summary>Asks where an untitled file is to be kept, suggesting its name; null where the person gives up.</summary>
    Task<string?> PickSavePath(string suggestedName);

    /// <summary>Says something in the status bar.</summary>
    void Say(string text);

    /// <summary>Drops a list to choose from under a button, narrowed by typing.</summary>
    void Drop(Control under, string title, string placeholder, IReadOnlyList<Choice> choices);
}
