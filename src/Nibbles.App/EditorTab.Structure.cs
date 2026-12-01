using Avalonia;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaEdit.Folding;
using AvaloniaEdit.Rendering;
using Nibbles.Core;

namespace Nibbles.App;

/// <summary>What the editor knows of the text's shape: its folds, its sticky lines and, for JSON, what is wrong.</summary>
internal sealed partial class EditorTab
{
    /// <summary>Past this, the text is not read through again as it changes.</summary>
    private const int MostStructured = 2 * 1024 * 1024;

    private readonly DispatcherTimer reshape = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private FoldingManager? folding;
    private StickyLines? sticky;
    private JsonUnderline? underline;
    private bool headerFolded;

    /// <summary>Raised when what is wrong with the text changes.</summary>
    public event EventHandler? ProblemChanged;

    /// <summary>What is wrong with a JSON file's text, or null.</summary>
    public JsonProblem? JsonProblem => underline?.Problem;

    public bool IsJson => System.IO.Path.GetExtension(file.Path).ToLowerInvariant() is ".json" or ".jsonc";

    private bool AllowsComments => System.IO.Path.GetExtension(file.Path).Equals(".jsonc", StringComparison.OrdinalIgnoreCase);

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
        string indent = tabs ? "\t" : new string(' ', text.TrimEnd().Contains('\n') ? size : 2);
        string newLine = Workspace.LineEndings(text) == "LF" ? "\n" : "\r\n";
        string formatted = Json.Format(text, indent, newLine);
        if (formatted != text)
        {
            int line = Editor.TextArea.Caret.Line;
            Editor.Document.Replace(0, Editor.Document.TextLength, formatted);
            Editor.CaretOffset = Editor.Document.GetLineByNumber(Math.Min(line, Editor.Document.LineCount)).Offset;
        }
    }

    /// <summary>Folds or opens every block.</summary>
    public void FoldAll(bool folded)
    {
        Reshape();
        foreach (FoldingSection section in folding?.AllFoldings ?? [])
        {
            section.IsFolded = folded;
        }
        gutter.InvalidateVisual();
    }

    private void StartStructure()
    {
        folding = FoldingManager.Install(Editor.TextArea);
        // The gutter draws the folds' chevrons in place of the editor's own boxed markers.
        foreach (FoldingMargin margin in Editor.TextArea.LeftMargins.OfType<FoldingMargin>().ToList())
        {
            Editor.TextArea.LeftMargins.Remove(margin);
        }
        gutter.Folding = folding;
        sticky = new StickyLines(Editor, gutter, file.Path);
        if (IsJson)
        {
            underline = new JsonUnderline();
            Editor.TextArea.TextView.BackgroundRenderers.Add(underline);
        }
        reshape.Tick += (_, _) => Reshape();
        Editor.TextChanged += (_, _) =>
        {
            reshape.Stop();
            reshape.Start();
        };
        Reshape();
    }

    private void Reshape()
    {
        reshape.Stop();
        var document = Editor.Document;
        if (folding is null || document.TextLength > MostStructured)
        {
            return;
        }
        List<string> lines = [.. document.Lines.Select(line => document.GetText(line))];
        IReadOnlyList<Fold> folds = IsMarkdown ? Folds.ForMarkdown(lines) : Folds.ByIndentation(lines, Editor.Options.IndentationSize);

        Fold? header = Header(lines);
        List<NewFolding> sections = [];
        foreach (Fold fold in folds)
        {
            // The heading line stays; what folds begins at its end.
            if (fold.Start != header?.Start)
            {
                sections.Add(new NewFolding(document.GetLineByNumber(fold.Start).EndOffset, document.GetLineByNumber(fold.End).EndOffset));
            }
        }
        if (header is not null)
        {
            // The header folds whole, behind a "# …" of its own, and starts folded the first time.
            sections.Add(new NewFolding(document.GetLineByNumber(header.Start).Offset, document.GetLineByNumber(header.End).EndOffset)
            {
                Name = "# …",
                DefaultClosed = !headerFolded,
            });
            headerFolded = true;
        }
        sections.Sort((a, b) => a.StartOffset.CompareTo(b.StartOffset));
        folding.UpdateFoldings(sections, -1);
        sticky?.SetFolds(folds);
        gutter.InvalidateVisual();

        if (underline is not null)
        {
            JsonProblem? problem = Json.Check(document.Text, AllowsComments);
            if (problem != underline.Problem)
            {
                underline.Problem = problem;
                Editor.TextArea.TextView.InvalidateLayer(underline.Layer);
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

    /// <summary>A wavy line under the place a JSON text goes wrong.</summary>
    private sealed class JsonUnderline : IBackgroundRenderer
    {
        public JsonProblem? Problem { get; set; }

        public KnownLayer Layer => KnownLayer.Selection;

        public void Draw(TextView textView, DrawingContext drawingContext)
        {
            if (Problem is not { } problem || !textView.VisualLinesValid || problem.Line > textView.Document.LineCount)
            {
                return;
            }
            var line = textView.Document.GetLineByNumber(problem.Line);
            int column = Math.Clamp(problem.Column - 1, 0, Math.Max(0, line.Length - 1));
            AvaloniaEdit.Document.TextSegment segment = new() { StartOffset = line.Offset + column, Length = Math.Max(1, line.Length - column) };
            Pen pen = new(Brush.Parse("#FF6B7A"), 1);
            foreach (Rect rect in BackgroundGeometryBuilder.GetRectsForSegment(textView, segment))
            {
                StreamGeometry wave = new();
                using (StreamGeometryContext path = wave.Open())
                {
                    path.BeginFigure(new Point(rect.Left, rect.Bottom), false);
                    bool up = true;
                    for (double x = rect.Left + 3; x < rect.Left + Math.Max(8, rect.Width) + 3; x += 3, up = !up)
                    {
                        path.LineTo(new Point(x, rect.Bottom - (up ? 2.5 : 0)));
                    }
                    path.EndFigure(false);
                }
                drawingContext.DrawGeometry(null, pen, wave);
            }
        }
    }
}
