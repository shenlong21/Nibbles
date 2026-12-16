using Nibbles.Core.Files;
using Nibbles.Core.Text;
using EditorConfig = Passenger.Text.EditorConfig;
using IndentOptions = Passenger.Text.IndentOptions;
using LineSeparator = Passenger.Text.LineSeparator;
using LineSeparators = Passenger.Text.LineSeparators;
using SearchQuery = Nibbles.Core.Files.SearchQuery;
using Search = Nibbles.Core.Files.Search;
using TextEditing = Passenger.Text.TextEditing;

namespace Nibbles.Editor;

/// <summary>What the .editorconfig files over a file, and the settings, ask of how it is indented and saved.</summary>
public sealed partial class EditorTab
{
    private EditorConfig conventions = EditorConfig.None;

    /// <summary>Set once the person picks line endings, which then win over <c>end_of_line</c>.</summary>
    private bool endingsChosen;

    /// <summary>What the settings ask of a save, where no .editorconfig speaks.</summary>
    public Func<(bool Trim, bool FinalNewline)> AskedOnSave { get; set; } = () => default;

    /// <summary>How to indent: what the status bar's menu chose, else what the .editorconfig says, else what the text
    /// suggests.</summary>
    public IndentOptions Indent
    {
        get
        {
            if (IndentOverride is { } picked)
            {
                return new IndentOptions(picked.Size, picked.Tabs, picked.Size);
            }
            (bool tabs, int size) = Workspace.Indentation(Sample);
            return Configured(new IndentOptions(size, tabs, size));
        }
    }

    /// <summary>Where <see cref="Indent"/> comes from: the menu's choice, an .editorconfig, or the file's own lines.</summary>
    public IndentSource IndentSource
    {
        get
        {
            if (IndentOverride is not null)
            {
                return IndentSource.Chosen;
            }
            (bool tabs, int size) = Workspace.Indentation(Sample);
            return conventions.Indent(new IndentOptions(size, tabs, size)) is null ? IndentSource.File : IndentSource.EditorConfig;
        }
    }

    /// <summary>The .editorconfig that set the indentation, for the status bar's tip, or null.</summary>
    public string? IndentFrom => conventions.IndentFrom;

    private IndentOptions Configured(IndentOptions found) => conventions.Indent(found) ?? found;

    /// <summary>Reads the .editorconfig files again: one may have changed since.</summary>
    public void ReadConventions() => conventions = remote is null ? EditorConfig.For(file.Path) : EditorConfig.None;

    /// <summary>Replaces a search's matches in the text, as one step to undo; how many there were.</summary>
    public int ReplaceMatches(SearchQuery query, string replacement)
    {
        if (Editor.IsReadOnly)
        {
            return 0;
        }
        (string text, int count) = Search.Replace(Editor.Text, query, replacement);
        if (count > 0)
        {
            int line = Editor.CaretPosition.Line;
            Editor.Document.SetText(text, Editor.Selections);
            Editor.CaretOffset = Editor.Document.Snapshot.GetLineStart(Math.Min(line, Editor.Document.Snapshot.LineCount - 1));
        }
        return count;
    }

    /// <summary>Does to the text what a save is asked to, as one step to undo. A line with a caret keeps its trailing
    /// space: the person may be typing on it when the autosave comes.</summary>
    private void Tidy()
    {
        ReadConventions();
        if (chosen is null && TextFile.Charset(conventions["charset"]) is { } charset)
        {
            file.Encoding = charset;
        }
        if (Editor.IsReadOnly)
        {
            return;
        }
        (bool trimAsked, bool finalAsked) = AskedOnSave();
        // Two spaces at the end of a Markdown line mean a line break: only an .editorconfig may take them.
        bool trim = conventions["trim_trailing_whitespace"] is null ? trimAsked && !IsMarkdown : conventions.TrimTrailingWhitespace;
        bool? final = conventions.FinalNewline ?? (finalAsked ? true : null);
        string? ending = !endingsChosen && conventions.EndOfLine is { } asked && asked != LineSeparator.CR ? LineSeparators.Held(asked) : null;
        if (ending is not null)
        {
            Editor.Document.LineEnding = ending;
        }
        if (!trim && final is null && ending is null)
        {
            return;
        }
        Passenger.Text.SelectionSet carets = Editor.Selections;
        if (TextEditing.Saving(Editor.Text, carets, trim, final, ending, Editor.Document.LineEnding) is { } plan)
        {
            Editor.Document.BreakUndoGroup();
            Editor.Document.Edit(plan.Edits, carets, plan.Selections);
            Editor.Document.BreakUndoGroup();
        }
    }
}
