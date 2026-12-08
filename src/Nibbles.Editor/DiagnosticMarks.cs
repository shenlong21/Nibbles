using Nibbles.Core.Text;
using Passenger.Editor;
using Passenger.Text;

namespace Nibbles.Editor;

/// <summary>What is wrong with an editor's text. The editor underlines each range and marks it down its scrollbar, and the
/// hover card reads the same list, so what is underlined, what is marked and what the card tells are one thing. A language
/// server's diagnostics are set here the same way a JSON file's are.</summary>
public sealed class DiagnosticMarks(CodeEditor editor)
{
    public IReadOnlyList<Diagnostic> Items { get; private set; } = [];

    public void Set(IReadOnlyList<Diagnostic> diagnostics)
    {
        if (diagnostics.SequenceEqual(Items))
        {
            return;
        }
        Items = diagnostics;
        List<Marker> markers = [];
        foreach (Diagnostic diagnostic in diagnostics)
        {
            if (Range(diagnostic) is var (start, length))
            {
                MarkerKind kind = diagnostic.Severity switch
                {
                    Severity.Error => MarkerKind.Error,
                    Severity.Warning => MarkerKind.Warning,
                    _ => MarkerKind.Info,
                };
                markers.Add(new Marker(new TextRange(start, Math.Min(length, editor.Document.Snapshot.Length - start)), kind,
                    $"Line {diagnostic.Line}: {diagnostic.Message}"));
            }
        }
        editor.SetMarkers([.. markers.OrderBy(marker => marker.Range.Start)]);
    }

    /// <summary>The range a diagnostic is of, in offsets; null where its line is no longer in the text.</summary>
    public (int Start, int Length)? Range(Diagnostic diagnostic)
    {
        TextSnapshot text = editor.Document.Snapshot;
        if (diagnostic.Line < 1 || diagnostic.Line > text.LineCount)
        {
            return null;
        }
        LineSpan line = text.GetLine(diagnostic.Line - 1);
        int column = Math.Clamp(diagnostic.Column - 1, 0, Math.Max(0, line.Length - 1));
        int start = line.Start + column;
        int length = Math.Clamp(diagnostic.Length, 1, Math.Max(1, text.Length - start));
        return (start, length);
    }

    /// <summary>The diagnostics whose ranges hold an offset, the most serious first.</summary>
    public IEnumerable<Diagnostic> At(int offset) =>
        Items.Where(d => Range(d) is var (start, length) && offset >= start && offset <= start + length)
            .OrderBy(d => d.Severity);
}
