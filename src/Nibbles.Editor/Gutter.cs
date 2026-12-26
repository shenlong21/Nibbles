using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Passenger.Editor;
using Passenger.Text;

namespace Nibbles.Editor;

/// <summary>What Nibbles adds to the editor's gutter, beside its line numbers and folds: a script's Run button, on the first
/// line selected or else the file's first, and the selecting of lines by pressing or dragging on the numbers.</summary>
public sealed class Gutter : IGutterColumn
{
    private readonly CodeEditor editor;
    private int? from;
    private int runLine;

    public Gutter(CodeEditor editor)
    {
        this.editor = editor;
        editor.SelectionChanged += (_, _) =>
        {
            if (Runnable && RunLine != runLine)
            {
                runLine = RunLine;
                Changed?.Invoke(this, EventArgs.Empty);
            }
        };
    }

    public event EventHandler? Changed;

    public event Action? RunRequested;

    /// <summary>Whether the file is a script, which has a Run button.</summary>
    public bool Runnable { get; init; }

    /// <summary>Where the editor's line numbers end, as last drawn; for what lines itself up with them.</summary>
    public double NumbersRight { get; private set; }

    private int RunLine => editor.Selections.Primary is { IsEmpty: false } selection
        ? editor.Document.Snapshot.GetLineFromOffset(selection.Start)
        : 0;

    public double Width(GutterFont font) => Runnable ? font.LineHeight : 0;

    public void Draw(GutterFrame frame)
    {
        NumbersRight = frame.NumbersRight;
        foreach (GutterLine line in frame.Lines)
        {
            if (!Runnable || line.Line != RunLine)
            {
                continue;
            }
            double side = frame.LineHeight / 2;
            Point at = new(frame.Left + (side / 2), line.Top + (side / 2));
            StreamGeometry play = new();
            using (StreamGeometryContext path = play.Open())
            {
                path.BeginFigure(at, true);
                path.LineTo(at + new Point(side * 0.9, side / 2));
                path.LineTo(at + new Point(0, side));
                path.EndFigure(true);
            }
            frame.Context.DrawGeometry(frame.Brush(BrushKeys.Run), null, play);
        }
    }

    /// <summary>Draws a column's words in the line numbers' colour, level with their line as the editor's own numbers are,
    /// from <paramref name="x"/> or, where they <paramref name="ends"/>, up to it.</summary>
    public static void DrawLabel(GutterFrame frame, GutterLine line, string words, double x, bool ends = false)
    {
        TextLine label = frame.Label(words, BrushKeys.LineNumber);
        label.Draw(frame.Context, new Point(ends ? x - label.WidthIncludingTrailingWhitespace : x, line.Top + ((frame.LineHeight - label.Height) / 2)));
    }

    public GutterAnswer Press(GutterPress press)
    {
        // What is right of the numbers (a change bar) is the next column's.
        if (press.Click.Context || (NumbersRight > 0 && press.Click.Position.X >= NumbersRight))
        {
            return GutterAnswer.Passed;
        }
        if (Runnable && press.OnStrip && press.Click.Line == RunLine)
        {
            RunRequested?.Invoke();
            return GutterAnswer.Taken;
        }
        from = press.Click.Line;
        editor.Focus();
        Select(press.Click.Line, press.Click.Line);
        return GutterAnswer.Dragging;
    }

    public void Drag(int line)
    {
        if (from is { } start)
        {
            Select(start, line);
        }
    }

    public bool Drop(GutterPress press)
    {
        from = null;
        return true;
    }

    /// <summary>Selects whole lines, the caret at the end the pointer went to.</summary>
    private void Select(int anchor, int to)
    {
        TextSnapshot text = editor.Document.Snapshot;
        int last = text.LineCount - 1;
        int start = text.GetLineStart(Math.Clamp(Math.Min(anchor, to), 0, last));
        int end = text.GetLine(Math.Clamp(Math.Max(anchor, to), 0, last)).EndIncludingBreak;
        editor.Selections = SelectionSet.Single(to < anchor ? new Selection(end, start) : new Selection(start, end));
    }
}
