using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Media;
using AvaloniaEdit.Editing;
using AvaloniaEdit.Folding;
using AvaloniaEdit.Rendering;
using Nibbles.Core.SourceControl;

namespace Nibbles.Editor;

/// <summary>The editor's gutter, laid out as Passenger's: right-aligned line numbers, the current one picked out, and
/// the folds' chevrons between the numbers and the code. No separator line.</summary>
public sealed class Gutter : AbstractMargin
{
    private const double PadLeft = 14;

    /// <summary>The room left of the numbers in a script, for the Run button.</summary>
    private const double RunPadLeft = 26;
    private const double PadRight = 22;

    private readonly TextArea area;
    private int? dragFrom;
    private bool hovered;

    public Gutter(TextArea area)
    {
        this.area = area;
        area.Caret.PositionChanged += (_, _) => InvalidateVisual();
        area.SelectionChanged += (_, _) => InvalidateVisual();
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        AttachedToVisualTree += (_, _) => EditorTheme.Changed += InvalidateVisual;
        DetachedFromVisualTree += (_, _) => EditorTheme.Changed -= InvalidateVisual;
    }

    /// <summary>Whether the file is a script, which has a Run button.</summary>
    public bool Runnable { get; set; }

    public event Action? RunRequested;

    private IReadOnlyList<ChangeMark> marks = [];

    /// <summary>The lines that differ from what is staged, drawn as bars against the left edge.</summary>
    public IReadOnlyList<ChangeMark> Marks
    {
        set
        {
            marks = value;
            InvalidateVisual();
        }
    }

    /// <summary>The line the Run button is on: the first selected, or else the file's first.</summary>
    private int RunLine => area.Selection.IsEmpty
        ? 1
        : Document.GetLineByOffset(area.Selection.SurroundingSegment.Offset).LineNumber;

    /// <summary>The editor's folds, once it has any.</summary>
    public FoldingManager? Folding { get; set; }

    protected override void OnTextViewChanged(TextView? oldTextView, TextView? newTextView)
    {
        if (oldTextView is not null)
        {
            oldTextView.VisualLinesChanged -= OnLinesChanged;
        }
        base.OnTextViewChanged(oldTextView, newTextView);
        if (newTextView is not null)
        {
            newTextView.VisualLinesChanged += OnLinesChanged;
        }
        OnLinesChanged(null, EventArgs.Empty);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        int digits = Math.Max(2, (Document?.LineCount ?? 1).ToString(CultureInfo.InvariantCulture).Length);
        return new Size((Runnable ? RunPadLeft : PadLeft) + Text(new string('0', digits), Brushes.Black).Width + PadRight, 0);
    }

    public override void Render(DrawingContext context)
    {
        // Drawn so that the whole gutter takes the pointer.
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        if (TextView is not { VisualLinesValid: true } view)
        {
            return;
        }
        IBrush plain = Brush(BrushKeys.LineNumber);
        IBrush current = Brush(BrushKeys.LineNumberCurrent);
        Pen chevron = new(plain, 1.2, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        foreach (VisualLine line in view.VisualLines)
        {
            var first = line.FirstDocumentLine;
            bool isCurrent = area.Caret.Line >= first.LineNumber && area.Caret.Line <= line.LastDocumentLine.LineNumber;
            FormattedText number = Text(first.LineNumber.ToString(CultureInfo.InvariantCulture), isCurrent ? current : plain);
            double y = line.GetTextLineVisualYPosition(line.TextLines[0], VisualYPosition.TextTop) - view.VerticalOffset;
            context.DrawText(number, new Point(Bounds.Width - PadRight - number.Width, y));

            foreach (ChangeMark mark in marks)
            {
                int at = first.LineNumber;
                if (mark.Kind == MarkKind.Deleted)
                {
                    // After the line it names; a deletion before the first line is named line 0.
                    if (at == Math.Max(1, mark.First))
                    {
                        context.FillRectangle(GitLook.Deleted, new Rect(0, mark.First == 0 ? line.VisualTop - view.VerticalOffset : y + number.Height - 2, 7, 3));
                    }
                }
                else if (at >= mark.First && at < mark.First + mark.Count)
                {
                    context.FillRectangle(mark.Kind == MarkKind.Added ? GitLook.Added : GitLook.Modified,
                        new Rect(0, line.VisualTop - view.VerticalOffset, 3, line.Height));
                }
            }

            if (Runnable && first.LineNumber == RunLine)
            {
                double centre = y + (number.Height / 2);
                StreamGeometry play = new();
                using (StreamGeometryContext path = play.Open())
                {
                    path.BeginFigure(new Point(8, centre - 5), true);
                    path.LineTo(new Point(17, centre));
                    path.LineTo(new Point(8, centre + 5));
                    path.EndFigure(true);
                }
                context.DrawGeometry(Brush(BrushKeys.Run), null, play);
            }

            if (FoldOn(first.LineNumber) is { } fold && (fold.IsFolded || hovered))
            {
                Point middle = new(Bounds.Width - (PadRight / 2), y + (number.Height / 2));
                (Point a, Point b, Point c) = fold.IsFolded
                    ? (new Point(-2, -4), new Point(2, 0), new Point(-2, 4))
                    : (new Point(-4, -2), new Point(0, 2), new Point(4, -2));
                context.DrawLine(chevron, middle + a, middle + b);
                context.DrawLine(chevron, middle + b, middle + c);
            }
        }
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        hovered = true;
        InvalidateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        hovered = false;
        InvalidateVisual();
    }

    /// <summary>A press on a chevron opens or closes its fold; one elsewhere selects the line, and a drag more lines.</summary>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || LineAt(e) is not { } line)
        {
            return;
        }
        e.Handled = true;
        if (Runnable && line == RunLine && e.GetPosition(this).X < RunPadLeft - 4)
        {
            RunRequested?.Invoke();
            return;
        }
        if (e.GetPosition(this).X >= Bounds.Width - PadRight && FoldOn(line) is { } fold)
        {
            fold.IsFolded = !fold.IsFolded;
            InvalidateVisual();
            return;
        }
        dragFrom = line;
        e.Pointer.Capture(this);
        area.Focus();
        Select(line, line);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (dragFrom is { } from && LineAt(e) is { } line)
        {
            Select(from, line);
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        dragFrom = null;
        e.Pointer.Capture(null);
    }

    private void OnLinesChanged(object? sender, EventArgs e)
    {
        InvalidateMeasure();
        InvalidateVisual();
    }

    private int? LineAt(PointerEventArgs e) => TextView is { VisualLinesValid: true } view
        ? view.GetVisualLineFromVisualTop(e.GetPosition(view).Y + view.VerticalOffset)?.FirstDocumentLine.LineNumber
        : null;

    private void Select(int from, int to)
    {
        var start = Document.GetLineByNumber(Math.Min(from, to));
        var end = Document.GetLineByNumber(Math.Max(from, to));
        int past = end.Offset + end.TotalLength;
        area.Caret.Offset = to < from ? start.Offset : past;
        area.Selection = Selection.Create(area, start.Offset, past);
    }

    private FoldingSection? FoldOn(int number)
    {
        if (Folding is null)
        {
            return null;
        }
        var line = Document.GetLineByNumber(number);
        return Folding.AllFoldings.FirstOrDefault(fold => fold.StartOffset >= line.Offset && fold.StartOffset <= line.EndOffset);
    }

    private IBrush Brush(string key) =>
        this.TryFindResource(key, ActualThemeVariant, out object? found) && found is IBrush brush ? brush : Brushes.Gray;

    private FormattedText Text(string text, IBrush brush) => new(
        text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
        new Typeface(GetValue(TextElement.FontFamilyProperty)), GetValue(TextElement.FontSizeProperty), brush);
}
