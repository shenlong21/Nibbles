using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Rendering;
using AvaloniaEdit;
using Nibbles.Core.Text;

namespace Nibbles.App.Editors;

/// <summary>The error stripe: a mark down the editor's right edge for each diagnostic, at the place in the file it is, the
/// worst over the rest where they meet. A mark says what it is on hover and takes the caret there on a click; between the
/// marks the stripe lets the pointer through to the scrollbar under it.</summary>
internal sealed class ErrorStripe : Control, ICustomHitTest
{
    private const double MarkHeight = Gaps.Tight;

    private readonly TextEditor editor;
    private readonly DiagnosticMarks marks;

    public ErrorStripe(TextEditor editor, DiagnosticMarks marks)
    {
        this.editor = editor;
        this.marks = marks;
        Width = Sizes.Stripe;
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Stretch;
        marks.Changed += (_, _) => InvalidateVisual();
        editor.TextChanged += (_, _) => InvalidateVisual();
    }

    /// <summary>The diagnostics with where each mark is, top to bottom, the least serious first so the worst is drawn last.</summary>
    private IEnumerable<(Diagnostic Diagnostic, Rect Mark)> Placed()
    {
        int lines = Math.Max(1, editor.Document.LineCount);
        double room = Math.Max(0, Bounds.Height - MarkHeight);
        foreach (Diagnostic diagnostic in marks.Items.OrderByDescending(d => d.Severity))
        {
            double y = lines == 1 ? 0 : (diagnostic.Line - 1) / (double)(lines - 1) * room;
            yield return (diagnostic, new Rect(0, y, Bounds.Width, MarkHeight));
        }
    }

    public bool HitTest(Point point) => Placed().Any(placed => placed.Mark.Inflate(Gaps.Hair).Contains(point));

    public override void Render(DrawingContext context)
    {
        foreach ((Diagnostic diagnostic, Rect mark) in Placed())
        {
            context.FillRectangle(Theming.Brush(this, Underlines.BrushKey(diagnostic.Severity)), mark, 1);
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        Point at = e.GetPosition(this);
        Diagnostic? under = Placed().Reverse().Where(placed => placed.Mark.Inflate(Gaps.Hair).Contains(at)).Select(placed => placed.Diagnostic).FirstOrDefault();
        ToolTip.SetTip(this, under is null ? null : $"Line {under.Line}: {under.Message}");
        Cursor = under is null ? null : new Cursor(StandardCursorType.Hand);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Point at = e.GetPosition(this);
        Diagnostic? under = Placed().Reverse().Where(placed => placed.Mark.Inflate(Gaps.Hair).Contains(at)).Select(placed => placed.Diagnostic).FirstOrDefault();
        if (under is not null && marks.Range(under) is var (start, _))
        {
            editor.CaretOffset = start;
            editor.TextArea.Caret.BringCaretToView();
            editor.TextArea.Focus();
            e.Handled = true;
        }
    }
}
