using Nibbles.Editor;

namespace Nibbles.App.Problems;

/// <summary>What Problems asks of the window around it.</summary>
internal interface IProblemsHost
{
    /// <summary>The open folder; null with none.</summary>
    string? Folder { get; }

    /// <summary>The editors open in the tab bar.</summary>
    IEnumerable<EditorTab> OpenEditors { get; }

    /// <summary>The editor in front, if any.</summary>
    EditorTab? Current { get; }

    /// <summary>Opens a file with a stretch of it chosen: a problem.</summary>
    void OpenAt(string path, int line, int column, int length);

    /// <summary>Brings Problems into view, or puts it away, as its stripe button does.</summary>
    void ShowPanel(bool shown);

    /// <summary>Puts words on the clipboard.</summary>
    void Copy(string text);

    /// <summary>Says something in the status bar.</summary>
    void Say(string text);
}
