using Avalonia.Controls;
using Nibbles.Core.Preferences;
using Nibbles.Editor;

namespace Nibbles.App.Explorer;

/// <summary>What the explorer asks of the window around it: opening and closing the editors a file is open in.</summary>
internal interface IExplorerHost
{
    /// <summary>The window a dialog belongs to.</summary>
    Window Owner { get; }

    /// <summary>The editor tab in front, if one is.</summary>
    EditorTab? ActiveEditor { get; }

    /// <summary>Whether the Explorer chooses the row of the file whose tab comes to the front (Always Select Opened File).
    /// Setting it keeps the choice.</summary>
    bool FollowsEditor { get; set; }

    /// <summary>Whether one click on a file's row opens it (Open a file with one click); off, a click only chooses the row and
    /// a double click or Enter opens it.</summary>
    bool OpensOnOneClick { get; }

    /// <summary>Opens Settings on a page, at a row.</summary>
    void ShowSettings(string page, Setting<Settings> row);

    /// <summary>Every open tab.</summary>
    IEnumerable<ITab> OpenTabs { get; }

    void OpenFile(string path);

    /// <summary>Compares two files in the diff tab: the first as it was, the second as it is.</summary>
    void CompareFiles(string left, string right);

    /// <summary>Drops the Go to File list under a title, and gives the full path of the file chosen to <paramref name="then"/>.</summary>
    void PickFile(string title, Action<string> then);

    /// <summary>Closes an editor tab without asking: its file has moved or gone.</summary>
    void CloseEditor(EditorTab tab);

    /// <summary>A file or folder was moved or renamed on the disk (before its editors are opened again), so what is kept
    /// by its path can follow it.</summary>
    void Moved(string from, string to);

    /// <summary>Begins the Explorer's reopening of the editors of what it moved, which ends when the scope is disposed: the files
    /// it brings to the front there keep the places they had in what is kept by use.</summary>
    IDisposable Reopening();

    /// <summary>A file or folder was deleted by the Explorer, so what is kept by its path lets it go.</summary>
    void Removed(string path);

    /// <summary>Whether the editors may be left: each saved, or the person agreed to leave what could not be.</summary>
    bool CanLeave();

    /// <summary>Does something to the disk, then reads the folder again, saying why in the status bar if it failed.</summary>
    void Try(Action work);

    void Say(string text);

    void CopyText(string text);

    void ShowInFileManager(string path);

    /// <summary>Opens a terminal in a folder.</summary>
    void TerminalHere(string folder);

    /// <summary>Opens Find in Files on a folder.</summary>
    void FindIn(string folder);

    /// <summary>Whether there is a repository that could ignore this path.</summary>
    bool CanIgnore(string path);

    void Ignore(string path);

    /// <summary>Asks for a name (a new file's, a file's new one) in a dialog, <paramref name="current"/> in it to begin with;
    /// null where the person gives up.</summary>
    Task<string?> AskNameAsync(string title, string current);

    /// <summary>Whether a drag onto the tree is something the window can put in a folder of this computer (rows of a server's
    /// page, say); the Explorer knows nothing of what it is.</summary>
    bool CanTake(DragItems items);

    /// <summary>Puts what a drag carried into a folder of the open folder.</summary>
    void Take(DragItems items, string folder);

    /// <summary>Takes a file or folder away: to the Recycle Bin where there is one.</summary>
    void Remove(string path);

    /// <summary>Asks before deleting, unless the person has said not to and it can be taken back.</summary>
    Task<bool> ConfirmDeleteAsync(string name);
}
