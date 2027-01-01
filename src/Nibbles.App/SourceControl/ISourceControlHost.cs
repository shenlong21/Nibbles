using Nibbles.Core.History;
using Avalonia.Controls;
using Nibbles.Editor;
using Nibbles.App.Shell;
using Nibbles.Core.Trust;

namespace Nibbles.App.SourceControl;

/// <summary>What source control asks of the window around it: the folder, the tabs, saving, and where to say things. The
/// window answers; the controller never reaches into it otherwise.</summary>
internal interface ISourceControlHost
{
    /// <summary>The open folder; null with none.</summary>
    string? Folder { get; }

    /// <summary>Which folders are trusted: Git runs only under a grant from it.</summary>
    TrustedFolders Trust { get; }

    /// <summary>Asks whether the open folder is trusted, past an earlier answer. Answers whether it is now, and the window
    /// still on it.</summary>
    Task<bool> AskTrustAsync();

    /// <summary>Asks about folders a dialog of the window needs, over that dialog. Answers whether all are trusted
    /// now.</summary>
    Task<bool> AskTrustForAsync(IReadOnlyList<string> folders, Window over);

    /// <summary>Where a dialog starts looking: the open folder, or with none the user's own.</summary>
    string Standing { get; }

    /// <summary>The window a dialog belongs to.</summary>
    Window Owner { get; }

    /// <summary>What the settings say an editor looks like, which a diff takes.</summary>
    EditorLook Look { get; }

    /// <summary>The editor tab in front, if one is.</summary>
    EditorTab? ActiveEditor { get; }

    /// <summary>Every open tab.</summary>
    IEnumerable<ITab> OpenTabs { get; }

    /// <summary>Whether an editor holds edits that could not be saved.</summary>
    bool HasUnsavedEdits { get; }

    /// <summary>Puts a tab in front, opening it first if it is not open.</summary>
    void Show(ITab tab);

    void SaveAll();

    /// <summary>Opens a file in an editor, on a line.</summary>
    void OpenFileAt(string path, int line);

    void OpenFile(string path);

    /// <summary>Puts text on the clipboard.</summary>
    void CopyText(string text);

    void ShowInFileManager(string path);

    /// <summary>Says something in the status bar.</summary>
    void Say(string text);

    /// <summary>The status bar's item for the Git work under way: its words with a ring, a click stopping it while it
    /// <paramref name="canStop"/>; nothing while <paramref name="words"/> is null.</summary>
    void ShowGitWork(string? words, bool canStop);

    /// <summary>Reads the folder again: the explorer and the repository.</summary>
    void Refresh();

    /// <summary>Marks the explorer's files again from the decorations.</summary>
    void Redecorate();

    /// <summary>The diff in front, or null where something else is.</summary>
    DiffTab? ActiveDiff { get; }

    /// <summary>Has Local History keep a text of a file.</summary>
    void Keep(string path, string text, VersionKind kind);

    /// <summary>Has Local History keep a file as it is on disk.</summary>
    void KeepFile(string path, VersionKind kind);

    /// <summary>Drops a list to choose from under a button, narrowed by typing.</summary>
    void Drop(Control under, string title, string placeholder, IReadOnlyList<Choice> choices);

    /// <summary>The repository's commands as choices, those that can run now.</summary>
    IEnumerable<Choice> GitCommands { get; }

    /// <summary>Shows the Git view.</summary>
    void ShowGitView();

    /// <summary>Opens a folder, asking whether here or in a new window where that matters.</summary>
    void OpenFolder(string folder);
}
