using Avalonia;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using Avalonia.Media;
using Nibbles.Core.Text;

namespace Nibbles.App.Editors;

/// <summary>What is wrong with an editor's text, and the underlines that say where: each diagnostic's range is underlined in
/// the shape of its severity (<see cref="Underlines"/>). The error stripe and the hover card read the same list, so what is
/// underlined, what is marked on the scrollbar and what the card tells are one thing. A language server's diagnostics are
/// set here the same way a JSON file's are.</summary>
internal sealed class DiagnosticMarks : IBackgroundRenderer
{
    private readonly TextEditor editor;
    private IReadOnlyList<Diagnostic> items = [];

    public DiagnosticMarks(TextEditor editor)
    {
        this.editor = editor;
        editor.TextArea.TextView.BackgroundRenderers.Add(this);
    }

    /// <summary>Raised when the diagnostics change.</summary>
    public event EventHandler? Changed;

    public IReadOnlyList<Diagnostic> Items => items;

    public KnownLayer Layer => KnownLayer.Selection;

    public void Set(IReadOnlyList<Diagnostic> diagnostics)
    {
        if (diagnostics.SequenceEqual(items))
        {
            return;
        }
        items = diagnostics;
        editor.TextArea.TextView.InvalidateLayer(Layer);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The range a diagnostic is of, in offsets; null where its line is no longer in the text.</summary>
    public (int Start, int Length)? Range(Diagnostic diagnostic)
    {
        TextDocument document = editor.Document;
        if (diagnostic.Line < 1 || diagnostic.Line > document.LineCount)
        {
            return null;
        }
        DocumentLine line = document.GetLineByNumber(diagnostic.Line);
        int column = Math.Clamp(diagnostic.Column - 1, 0, Math.Max(0, line.Length - 1));
        int start = line.Offset + column;
        int length = Math.Clamp(diagnostic.Length, 1, Math.Max(1, document.TextLength - start));
        return (start, length);
    }

    /// <summary>The diagnostics whose ranges hold an offset, the most serious first.</summary>
    public IEnumerable<Diagnostic> At(int offset) =>
        items.Where(d => Range(d) is var (start, length) && offset >= start && offset <= start + length)
            .OrderBy(d => d.Severity);

    public void Draw(TextView textView, DrawingContext drawingContext)
    {
        if (!textView.VisualLinesValid)
        {
            return;
        }
        foreach (Diagnostic diagnostic in items.OrderByDescending(d => d.Severity))
        {
            if (Range(diagnostic) is not var (start, length))
            {
                continue;
            }
            IBrush brush = Theming.Brush(editor, Underlines.BrushKey(diagnostic.Severity));
            foreach (Rect rect in BackgroundGeometryBuilder.GetRectsForSegment(textView, new TextSegment { StartOffset = start, Length = length }))
            {
                Underlines.Draw(drawingContext, rect, diagnostic.Severity, brush);
            }
        }
    }
}
