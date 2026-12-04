using Avalonia.Controls;

namespace Nibbles.App.FindInFiles;

/// <summary>What find in files asks of the window around it.</summary>
internal interface ISearchHost
{
    /// <summary>The editor's size, which the preview takes.</summary>
    double FontSize { get; }

    /// <summary>Saves the editors, so that what is searched is what is seen.</summary>
    void SaveAll();

    /// <summary>Shows the popup over the window.</summary>
    void ShowPopup(Control popup);

    /// <summary>Closes it, the keys going back where they were.</summary>
    void ClosePopup();

    /// <summary>Opens a file with a stretch of it chosen: a match.</summary>
    void OpenAt(string path, int line, int column, int length);
}
