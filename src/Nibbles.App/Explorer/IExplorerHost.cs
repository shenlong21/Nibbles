using Avalonia.Controls;
using Nibbles.App.Editors;

namespace Nibbles.App.Explorer;

/// <summary>What the explorer asks of the window around it: opening and closing the editors a file is open in.</summary>
internal interface IExplorerHost
{
    /// <summary>The window a dialog belongs to.</summary>
    Window Owner { get; }

    /// <summary>The editor tab in front, if one is.</summary>
    EditorTab? ActiveEditor { get; }

    /// <summary>Every open tab.</summary>
    IEnumerable<ITab> OpenTabs { get; }

    void OpenFile(string path);

    /// <summary>Closes an editor tab without asking: its file has moved or gone.</summary>
    void CloseEditor(EditorTab tab);

    /// <summary>Whether the editors may be left: each saved, or the person agreed to leave what could not be.</summary>
    bool CanLeave();

    /// <summary>Does something to the disk, then reads the folder again, saying why in the status bar if it failed.</summary>
    void Try(Action work);
}
