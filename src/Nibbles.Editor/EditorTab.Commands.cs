using Nibbles.Core.Text;
using Passenger.Editor;
using Passenger.Text;

namespace Nibbles.Editor;

/// <summary>The editor's own commands: deleting along a line, stepping through a symbol's uses, finding the word at the caret.</summary>
public sealed partial class EditorTab
{
    /// <summary>Deletes from each caret to its line's end (or start), never past the line; a selection is deleted as it is.
    /// One step to undo. False where the text is only read or nothing was there to take.</summary>
    public bool DeleteAlongLine(bool toEnd)
    {
        if (Editor.IsReadOnly)
        {
            return false;
        }
        IReadOnlyList<Stretch> stretches = LineEdits.Along(
            Editor.Text, Editor.Selections.Items.Select(selection => (selection.Start, selection.End)), toEnd);
        if (stretches.Count == 0)
        {
            return false;
        }
        Editor.ApplyEdits([.. stretches.Select(stretch => new TextEdit(stretch.Start, stretch.Length, string.Empty))]);
        return true;
    }

    /// <summary>Lights these uses of a symbol, which stay until an edit or Escape.</summary>
    public void ShowUsages(IReadOnlyList<UsageHighlight> uses) => Editor.SetUsageHighlights(uses, keep: true);

    /// <summary>The uses lit now.</summary>
    public IReadOnlyList<UsageHighlight> Usages => Editor.UsageHighlights;

    /// <summary>Puts the caret at the start of the next (or previous) lit use after (before) it, going round at the ends;
    /// false where none is lit.</summary>
    public bool StepUsage(bool next)
    {
        IReadOnlyList<UsageHighlight> uses = Editor.UsageHighlights;
        if (uses.Count == 0)
        {
            return false;
        }
        int caret = Editor.CaretOffset;
        UsageHighlight target = next
            ? uses.FirstOrDefault(use => use.Range.Start > caret, uses[0])
            : uses.LastOrDefault(use => use.Range.Start < caret, uses[^1]);
        // A step keeps the lit uses, which a plain caret move would let go.
        Editor.Selections = SelectionSet.Single(target.Range.Start);
        Editor.SetUsageHighlights(uses, keep: true);
        Editor.Focus();
        return true;
    }

    /// <summary>The whole-word matches of the word at the caret, as uses found by text; none where the caret is not on a word.</summary>
    public IReadOnlyList<UsageHighlight> WordMatches()
    {
        string word = WordAtCaret();
        if (word.Length == 0 || !word.All(IsWord))
        {
            return [];
        }
        SearchResult found = TextSearch.FindAll(Editor.Document.Snapshot, new SearchQuery(word, true, true, false), TextSearch.AtOnce);
        return [.. found.Matches.Select(match => new UsageHighlight(match, IsWrite: false, ByText: true))];
    }

    /// <summary>Makes the word at the caret the find's text and chooses its next (or previous) whole-word match, the find bar
    /// left shut. False where the caret is not on a word.</summary>
    public bool FindAtCaret(bool forward, FindOptions options)
    {
        if (Previewing)
        {
            return false;
        }
        string word = WordAtCaret();
        if (word.Length == 0)
        {
            return false;
        }
        findBar ??= AddFindBar(options);
        findBar.FindWord(word, forward);
        return true;
    }

    private FindBar AddFindBar(FindOptions options)
    {
        FindBar bar = new(Editor, options);
        host.Children.Add(bar);
        return bar;
    }

    /// <summary>Opens the find bar if it is shut (one open is left as it is, its replace row too) and turns In Selection
    /// over.</summary>
    public void FindInSelection(FindOptions options)
    {
        if (findBar is not { IsVisible: true })
        {
            Find(replace: false, options);
        }
        findBar?.ToggleInSelection();
    }
}
