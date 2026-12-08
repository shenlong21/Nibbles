using Nibbles.Core.Files;

namespace Nibbles.App.FindInFiles;

/// <summary>Find in Files: the popup over the window, searching the open folder, and opening a match where it is. The
/// popup is kept while the folder is, with its query, its options and what it found.</summary>
internal sealed class SearchController(ISearchHost host)
{
    private FindInFilesPopup? popup;
    private string folder = string.Empty;

    /// <summary>The folder searched; setting it drops what was asked and found in the last.</summary>
    public string Folder
    {
        set
        {
            folder = value;
            popup = null;
        }
    }

    /// <summary>Opens the popup, with words to look for where there are some, and searches the open folder, or the one
    /// inside it that <paramref name="within"/> names.</summary>
    public void Start(string? text, string? within = null)
    {
        string searched = within ?? folder;
        if (popup is null || !Paths.Same(popup.Folder, searched))
        {
            popup = new FindInFilesPopup(searched, () => host.FontSize, host.SaveAll,
                Paths.Same(searched, folder) ? null : Path.GetRelativePath(folder, searched));
            popup.Done += Chosen;
        }
        host.ShowPopup(popup);
        popup.Begin(text);
    }

    private void Chosen(SearchLine? line)
    {
        host.ClosePopup();
        if (line is not null)
        {
            host.OpenAt(line.File, line.Line, line.Column, line.Length);
        }
    }
}
