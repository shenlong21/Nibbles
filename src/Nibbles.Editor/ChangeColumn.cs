using Avalonia;
using Avalonia.Media;
using Passenger.Editor;
using Passenger.Text;

namespace Nibbles.Editor;

/// <summary>The gutter's change bars against the code, as Passenger's ChangeColumn: a bar for lines added, one broken into
/// dashes for lines changed, a wedge where lines were removed, so that colour is not the only difference. A press on one
/// raises <see cref="Pressed"/>.</summary>
public sealed class ChangeColumn(CodeEditor editor) : IGutterColumn
{
    private const double StripWidth = 8; // design-rule: drawn
    private const double BarWidth = 3; // design-rule: drawn
    private const double Dash = 3; // design-rule: drawn
    private const double DashPeriod = 5; // design-rule: drawn
    private const double Wedge = 4; // design-rule: drawn

    /// <summary>Never raised: its width stays, and the editor draws again as the marks are set.</summary>
    public event EventHandler? Changed
    {
        add { }
        remove { }
    }

    /// <summary>A press on a change, with the line (from zero) pressed.</summary>
    public event Action<int>? Pressed;

    public double Width(GutterFont font) => StripWidth;

    public void Draw(GutterFrame frame)
    {
        double x = frame.Left + StripWidth - BarWidth - 1;
        foreach (ChangeMark change in editor.ChangeMarks)
        {
            if (change.Line + Math.Max(1, change.Count) <= frame.First || change.Line > frame.Last + 1)
            {
                continue;
            }
            double top = frame.TopOf(change.Line);
            if (change.Kind == ChangeMarkKind.Deleted)
            {
                StreamGeometry wedge = new();
                using (StreamGeometryContext path = wedge.Open())
                {
                    path.BeginFigure(new Point(x - 1, top - Wedge), true);
                    path.LineTo(new Point(x + Wedge, top));
                    path.LineTo(new Point(x - 1, top + Wedge));
                    path.EndFigure(true);
                }
                frame.Context.DrawGeometry(frame.Brush(BrushKeys.GitDeleted), null, wedge);
                continue;
            }
            double bottom = frame.BottomOf(Math.Min(change.Line + change.Count - 1, frame.LineCount - 1));
            Rect bar = new(x, top + 1, BarWidth, Math.Max(1, bottom - top - 2));
            if (change.Kind == ChangeMarkKind.Added)
            {
                frame.Context.FillRectangle(frame.Brush(BrushKeys.GitAdded), bar);
                continue;
            }
            IBrush brush = frame.Brush(BrushKeys.GitModified);
            for (double y = bar.Top; y < Math.Min(bar.Bottom, frame.Height); y += DashPeriod)
            {
                frame.Context.FillRectangle(brush, new Rect(x, y, BarWidth, Math.Min(Dash, bar.Bottom - y)));
            }
        }
    }

    public GutterAnswer Press(GutterPress press)
    {
        int line = press.Click.Line;
        if (press.Click.Context || !press.OnStrip || !editor.ChangeMarks.Any(change => change.Count == 0
            ? line == change.Line || line == change.Line - 1
            : line >= change.Line && line < change.Line + change.Count))
        {
            return GutterAnswer.Passed;
        }
        Pressed?.Invoke(line);
        return GutterAnswer.Taken;
    }
}
