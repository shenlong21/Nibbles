namespace Nibbles.App.Results;

/// <summary>What the Find window asks of the window around it.</summary>
internal interface IResultsHost
{
    /// <summary>Opens a file with a stretch of it chosen: a found line.</summary>
    void OpenAt(string path, int line, int column, int length);

    /// <summary>Brings the Find window into view, or puts it away, as its stripe button does.</summary>
    void ShowPanel(bool shown);

    /// <summary>Says something in the status bar.</summary>
    void Say(string text);
}
