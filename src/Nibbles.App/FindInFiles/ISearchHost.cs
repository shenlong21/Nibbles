using Avalonia.Controls;
using Nibbles.App.Results;
using Nibbles.Core.History;
using Nibbles.Editor;

namespace Nibbles.App.FindInFiles;

/// <summary>What find in files asks of the window around it.</summary>
internal interface ISearchHost
{
    /// <summary>What the settings say an editor looks like, which the preview takes.</summary>
    EditorLook Look { get; }

    /// <summary>Whether what was searched is also kept in the Find window once a match is gone to.</summary>
    bool KeepsFound { get; }

    /// <summary>Saves the editors, so that what is searched is what is seen.</summary>
    void SaveAll();

    /// <summary>The window a question belongs to.</summary>
    Window Owner { get; }

    /// <summary>The editor a file is open in, if it is.</summary>
    EditorTab? Editor(string path);

    /// <summary>Says something in the status bar.</summary>
    void Say(string text);

    /// <summary>Has Local History keep a file as it is on disk.</summary>
    void KeepFile(string path, VersionKind kind);

    /// <summary>Keeps what was found in the Find window, and shows it.</summary>
    void Keep(Found found);

    /// <summary>Shows the popup over the window.</summary>
    void ShowPopup(PopupBox popup);

    /// <summary>Closes it, the keys going back where they were.</summary>
    void ClosePopup();

    /// <summary>Opens a file with a stretch of it chosen: a match.</summary>
    void OpenAt(string path, int line, int column, int length);
}
