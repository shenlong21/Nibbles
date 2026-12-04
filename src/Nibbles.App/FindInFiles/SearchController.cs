namespace Nibbles.App.FindInFiles;

/// <summary>Find in files: the Search view, searching the open folder, and opening a match where it is.</summary>
internal sealed class SearchController
{
    private readonly SearchPanel panel;

    public SearchController(ISearchHost host, SearchPanel panel)
    {
        this.panel = panel;
        panel.Chosen += match => host.OpenAt(match.File, match.Line, match.Column, match.Length);
        panel.Saving = host.SaveAll;
    }

    /// <summary>The folder searched; setting it clears what was found in the last.</summary>
    public string Folder
    {
        set
        {
            panel.Folder = value;
            panel.Clear();
        }
    }

    /// <summary>Puts the keys in the query, with words to look for where there are some, and searches.</summary>
    public void Start(string? text) => panel.Start(text);
}
