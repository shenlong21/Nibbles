using Avalonia.Threading;
using Nibbles.Core.Files;
using Nibbles.Core.Text;
using Passenger.Editor;
using Passenger.Text;

namespace Nibbles.Editor;

/// <summary>What the editor knows of the text's shape: its folds, its sticky lines and, for JSON, what is wrong.</summary>
public sealed partial class EditorTab
{
    /// <summary>Past this, the text is not read through again as it changes.</summary>
    private const int MostStructured = 2 * 1024 * 1024;

    private readonly DispatcherTimer reshape = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private StickyLines? sticky;
    private JsonProblem? jsonProblem;
    private bool headerFolded;

    /// <summary>Raised when what is wrong with the text changes.</summary>
    public event EventHandler? ProblemChanged;

    /// <summary>What is wrong with a JSON file's text, or null.</summary>
    public JsonProblem? JsonProblem => jsonProblem;

    public bool IsJson => Languages.Of(file.Path)?.Json == true;

    private bool AllowsComments => Languages.Of(file.Path)?.Comments == true;

    /// <summary>Lays the JSON out afresh, as one step to undo; a text with something wrong is left alone.</summary>
    public void FormatJson()
    {
        if (!IsJson || Editor.IsReadOnly)
        {
            return;
        }
        Reshape();
        string text = Editor.Text;
        if (Json.Check(text, AllowsComments) is not null)
        {
            return;
        }
        (bool tabs, int size) = Workspace.Indentation(text);
        // A file on one line says nothing of its indentation.
        size = text.TrimEnd().Contains('\n') ? size : 2;
        Passenger.Text.IndentOptions asked = Configured(new Passenger.Text.IndentOptions(size, tabs, size));
        string indent = asked.UseTabs ? "\t" : new string(' ', asked.Size);
        string newLine = Workspace.LineEndings(text) == "LF" ? "\n" : "\r\n";
        string formatted = Json.Format(text, indent, newLine);
        if (formatted != text)
        {
            int line = Editor.CaretPosition.Line;
            Editor.Document.SetText(formatted, Editor.Selections);
            Editor.CaretOffset = Editor.Document.Snapshot.GetLineStart(Math.Min(line, Editor.Document.Snapshot.LineCount - 1));
        }
    }

    /// <summary>Folds or opens every block.</summary>
    public void FoldAll(bool folded)
    {
        Reshape();
        Editor.SetFoldRegions([.. Editor.FoldRegions.Select(region => region with { Folded = folded })]);
    }

    private void StartStructure()
    {
        sticky = new StickyLines(Editor, gutter, file.Path);
        reshape.Tick += (_, _) => Reshape();
        Editor.Document.Changed += (_, _) =>
        {
            reshape.Stop();
            reshape.Start();
        };
        Reshape();
    }

    private void Reshape()
    {
        reshape.Stop();
        TextSnapshot text = Editor.Document.Snapshot;
        if (text.Length > MostStructured)
        {
            return;
        }
        List<string> lines = [.. Enumerable.Range(0, text.LineCount).Select(text.GetLineText)];
        IReadOnlyList<Fold> folds = IsMarkdown ? Folds.ForMarkdown(lines) : Folds.ByIndentation(lines, Editor.Indent.Size);

        // What was folded stays so: the editor carries a region's start along with the edits.
        HashSet<int> closed = [.. Editor.FoldRegions.Where(region => region.Folded).Select(region => region.Start)];
        Fold? header = Header(lines);
        List<FoldRegion> regions = [];
        foreach (Fold fold in folds)
        {
            if (fold.Start != header?.Start)
            {
                int start = text.GetLine(fold.Start - 1).End;
                regions.Add(new FoldRegion(start, text.GetLine(fold.End - 1).End, "…", closed.Contains(start)));
            }
        }
        if (header is not null)
        {
            // The header folds behind its first line, and starts folded the first time.
            int start = text.GetLine(header.Start - 1).End;
            regions.Add(new FoldRegion(start, text.GetLine(header.End - 1).End, "# …", !headerFolded || closed.Contains(start)));
            headerFolded = true;
        }
        Editor.SetFoldRegions([.. regions.OrderBy(region => region.Start)]);
        sticky?.SetFolds(folds);

        if (IsJson)
        {
            string whole = text.ToString();
            JsonProblem? problem = Json.Check(whole, AllowsComments);
            if (problem != jsonProblem)
            {
                jsonProblem = problem;
                jsonDiagnostics = Diagnostics.FromJson(problem, whole);
                ShowMarks();
                ProblemChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>The comment lines a script opens with, when there are three or more.</summary>
    private Fold? Header(IReadOnlyList<string> lines)
    {
        if (IsMarkdown)
        {
            return null;
        }
        int first = 0, last = 0;
        for (int i = 0; i < lines.Count; i++)
        {
            string text = lines[i].TrimStart();
            if (i == 0 && text.StartsWith("#!", StringComparison.Ordinal))
            {
                continue;
            }
            if (!text.StartsWith('#'))
            {
                break;
            }
            first = first == 0 ? i + 1 : first;
            last = i + 1;
        }
        return first > 0 && last - first >= 2 ? new Fold(first, last) : null;
    }
}
