namespace Nibbles.App.FindInFiles;

/// <summary>What find in files asks of the window around it.</summary>
internal interface ISearchHost
{
    /// <summary>Saves the editors, so that what is searched is what is seen.</summary>
    void SaveAll();

    /// <summary>Opens a file with a stretch of it chosen: a match.</summary>
    void OpenAt(string path, int line, int column, int length);
}
