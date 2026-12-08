using Nibbles.App.Results;
using Nibbles.Core.Files;
using Nibbles.Core.History;

namespace Nibbles.App.FindInFiles;

/// <summary>Find in Files: the popup over the window, searching the open folder, and opening a match where it is. The
/// popup is kept while the folder is, with its query, its options and what it found.</summary>
internal sealed class SearchController(ISearchHost host)
{
    /// <summary>The most lines the Find window keeps of one search.</summary>
    private const int MostKept = 5000;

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
    public void Start(string? text, string? within = null, bool replace = false)
    {
        string searched = within ?? folder;
        if (popup is null || !Paths.Same(popup.Folder, searched))
        {
            popup = new FindInFilesPopup(searched, () => host.FontSize, host.SaveAll,
                Paths.Same(searched, folder) ? null : Path.GetRelativePath(folder, searched));
            popup.Done += Chosen;
            FindInFilesPopup made = popup;
            made.KeepRequested += query => Keep(made.Folder, query);
            made.ReplaceRequested += (query, replacement) => ReplaceAll(made, query, replacement);
        }
        popup.Replacing = replace;
        host.ShowPopup(popup);
        popup.Begin(text);
    }

    /// <summary>Searches again, further than the popup does, and keeps what is found in the Find window.</summary>
    private async void Keep(string searched, SearchQuery query)
    {
        host.ClosePopup();
        Task<IReadOnlyList<SearchLine>> Again()
        {
            host.SaveAll();
            return Task.Run(() => Search.InFiles(searched, query, MostKept));
        }
        try
        {
            host.Keep(new Found($"\"{query.Text}\"", searched, await Again(), Again));
        }
        catch (Exception failed) when (failed is IOException or ArgumentException)
        {
            host.Say($"Could not search: {failed.Message}");
        }
    }

    /// <summary>Replaces every match in the folder searched, once the person agrees to the files named: in an open file's
    /// editor, where it can be undone, and on disk for the rest.</summary>
    private async void ReplaceAll(FindInFilesPopup from, SearchQuery query, string replacement)
    {
        host.SaveAll();
        IReadOnlyList<SearchedFile> found;
        try
        {
            found = await Task.Run(() => Search.Matching(from.Folder, query));
        }
        catch (Exception failed) when (failed is ArgumentException or IOException)
        {
            // The popup's own search says what is wrong.
            return;
        }
        if (found.Count == 0)
        {
            return;
        }
        string asked = $"Replace {Counted(found.Sum(file => file.Matches), "match", "matches")} of \"{query.Text}\" with \"{replacement}\" "
            + $"in {Counted(found.Count, "file", "files")}? Only files open in a tab can be undone.";
        bool agreed = await Dialogs.ConfirmAsync(host.Owner, "Replace in Files", asked, "Replace All",
            [.. found.Select(file => Path.GetRelativePath(from.Folder, file.File))]);
        if (!agreed)
        {
            Back(from);
            return;
        }
        int matches = 0, files = 0;
        List<string> left = [];
        foreach (SearchedFile file in found)
        {
            try
            {
                int replaced = await Replace(file.File, query, replacement);
                matches += replaced;
                files += replaced > 0 ? 1 : 0;
            }
            catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException
                or System.Text.EncoderFallbackException or ArgumentException)
            {
                left.Add(Path.GetFileName(file.File));
            }
        }
        host.Say($"Replaced {Counted(matches, "match", "matches")} in {Counted(files, "file", "files")}"
            + (left.Count == 0 ? string.Empty : $"; could not write {string.Join(", ", left)}"));
        Back(from);
    }

    /// <summary>The question took the popup down: it comes back, showing what is there now.</summary>
    private void Back(FindInFilesPopup from)
    {
        host.ShowPopup(from);
        from.SearchAgain();
    }

    private async Task<int> Replace(string path, SearchQuery query, string replacement)
    {
        // An editor that shows the file as it is takes the change itself; one that shows it otherwise reads it again.
        if (host.Editor(path) is not { Notice: null } tab)
        {
            host.KeepFile(path, VersionKind.Opened);
            int replaced = await Task.Run(() => Search.ReplaceInFile(path, query, replacement));
            host.KeepFile(path, VersionKind.Replaced);
            return replaced;
        }
        if (tab.IsDirty)
        {
            throw new IOException("It has changes that could not be saved.");
        }
        int count = tab.ReplaceMatches(query, replacement);
        tab.Save(VersionKind.Replaced);
        return tab.Problem is { } problem ? throw new IOException(problem) : count;
    }

    private static string Counted(int count, string one, string many) => $"{count} {(count == 1 ? one : many)}";

    private void Chosen(SearchLine? line)
    {
        host.ClosePopup();
        if (line is not null)
        {
            if (host.KeepsFound && popup is { } from)
            {
                Keep(from.Folder, from.Query);
            }
            host.OpenAt(line.File, line.Line, line.Column, line.Length);
        }
    }
}
