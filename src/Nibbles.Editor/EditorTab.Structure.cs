using System.ComponentModel;
using Avalonia.Threading;
using Nibbles.Core.Files;
using Nibbles.Core.Lsp;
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
    private TextSnapshot? kindsFor;

    /// <summary>Raised when what is wrong with the text changes.</summary>
    public event EventHandler? ProblemChanged;

    /// <summary>What is wrong with a JSON file's text, or null.</summary>
    public JsonProblem? JsonProblem => jsonProblem;

    public bool IsJson => Languages.Of(Source)?.Json == true;

    private bool AllowsComments => Languages.Of(Source)?.Comments == true;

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
        sticky = new StickyLines(Editor, gutter, Source);
        reshape.Tick += (_, _) => Reshape();
        Editor.Document.Changed += (_, _) =>
        {
            reshape.Stop();
            reshape.Start();
        };
        PropertyChanged += OnStructureNameChanged;
        Reshape();
    }

    /// <summary>A remote file renamed is coloured by its new name, so its sticky lines are made again for it.</summary>
    private void OnStructureNameChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Name) && IsRemote && sticky is not null)
        {
            int at = host.Children.IndexOf(sticky);
            StickyLines renamed = new(Editor, gutter, Source) { Opacity = sticky.Opacity, IsHitTestVisible = sticky.IsHitTestVisible };
            host.Children[at] = renamed;
            sticky = renamed;
            Reshape();
        }
    }

    private void Reshape()
    {
        reshape.Stop();
        TextSnapshot text = Editor.Document.Snapshot;
        if (text.Length > MostStructured)
        {
            return;
        }
        List<string> lines = LinesOf(text);
        IReadOnlyList<Fold> folds = Shape(lines);
        SetRegions(text, lines, folds);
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

    private static List<string> LinesOf(TextSnapshot text) => [.. Enumerable.Range(0, text.LineCount).Select(text.GetLineText)];

    private IReadOnlyList<Fold> Shape(IReadOnlyList<string> lines) =>
        IsMarkdown ? Folds.ForMarkdown(lines) : Folds.ByIndentation(lines, Editor.Indent.Size);

    /// <summary>Gives the editor these folds as its regions, what was folded staying so.</summary>
    private void SetRegions(TextSnapshot text, IReadOnlyList<string> lines, IReadOnlyList<Fold> folds)
    {
        // What was folded stays so: the editor carries a region's start along with the edits.
        HashSet<int> closed = [.. Editor.FoldRegions.Where(region => region.Folded).Select(region => region.Start)];
        Fold? header = Header(lines);
        List<FoldRegion> regions = [];
        foreach (Fold fold in folds)
        {
            if (fold.Start != header?.Start)
            {
                int start = text.GetLine(fold.Start - 1).End;
                regions.Add(new FoldRegion(start, text.GetLine(fold.End - 1).End, "…", closed.Contains(start), KindOf(fold.Kind)));
            }
        }
        if (header is not null)
        {
            // The header folds behind its first line, and starts folded the first time.
            int start = text.GetLine(header.Start - 1).End;
            regions.Add(new FoldRegion(start, text.GetLine(header.End - 1).End, "# …", !headerFolded || closed.Contains(start), FoldKind.FileHeader));
            headerFolded = true;
        }
        Editor.SetFoldRegions([.. regions.OrderBy(region => region.Start)]);
    }

    private static FoldKind KindOf(FoldPart part) => part switch
    {
        FoldPart.Body => FoldKind.Body,
        FoldPart.DocComment => FoldKind.DocComment,
        FoldPart.Comment => FoldKind.Comment,
        FoldPart.Header => FoldKind.FileHeader,
        _ => FoldKind.Code,
    };

    /// <summary>Lays the folds out afresh, then runs one of the editor's folding actions (<see cref="EditorActions"/>) at the
    /// caret, as Fold All does.</summary>
    public void RunFold(string action)
    {
        // Folds that <see cref="FoldKindsAsync"/> just marked are not laid out again, which would lose their kinds.
        if (!ReferenceEquals(kindsFor, Editor.Document.Snapshot))
        {
            Reshape();
        }
        Editor.TryExecute(action);
    }

    /// <summary>Folds what is at <paramref name="level"/> (1 to 5) and deeper, and opens what is above it.</summary>
    public void FoldToLevel(int level)
    {
        Reshape();
        IReadOnlyList<FoldRegion> regions = Editor.FoldRegions;
        bool[] folded = FoldActions.ToLevel(regions, level - 1);
        Editor.SetFoldRegions([.. regions.Select((region, i) => region with { Folded = folded[i] })]);
    }

    /// <summary>Marks each fold with what it holds (a member's body, a doc comment), from the language server's document
    /// symbols and comment ranges where it has them, else from the file's own lines, so the commands that fold by kind can
    /// choose. Asked when such a command runs, not at each edit.</summary>
    public async Task FoldKindsAsync()
    {
        Reshape();
        TextSnapshot text = Editor.Document.Snapshot;
        if (text.Length > MostStructured)
        {
            return;
        }
        IReadOnlyList<LspSymbol> symbols = [];
        IReadOnlyList<(int Start, int End)>? comments = null;
        using CancellationTokenSource limit = new(TimeSpan.FromSeconds(5));
        try
        {
            if (IsMarkdown)
            {
                symbols = MarkdownHeadings.Of(Editor.Text);
            }
            else if (language is not null)
            {
                symbols = await language.SymbolsAsync(limit.Token);
                IReadOnlyList<LspFoldingRange> ranges = await language.FoldingRangesAsync(limit.Token);
                comments = ranges.Count == 0
                    ? null
                    : [.. ranges.Where(range => range.Kind == LspFoldingRange.CommentKind).Select(range => (range.StartLine + 1, range.EndLine + 1))];
            }
        }
        catch (Exception failed) when (failed is OperationCanceledException or LspException or IOException)
        {
            symbols = [];
            comments = null;
        }
        // The text may have moved on while the server answered: what it said is read against the text as it is now.
        text = Editor.Document.Snapshot;
        List<string> lines = LinesOf(text);
        IReadOnlyList<Fold> classified = Folds.Classify(Shape(lines), lines, symbols, comments, Languages.Of(Source));
        SetRegions(text, lines, classified);
        kindsFor = text;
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
