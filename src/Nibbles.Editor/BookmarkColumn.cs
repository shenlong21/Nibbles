using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Passenger.Editor;

namespace Nibbles.Editor;

/// <summary>The gutter's bookmarks, left of the line numbers, as Passenger's: a ribbon on each line the editor's decorations
/// bookmark, a numbered one's digit in its place, read for the lines on screen. A press on it is the gutter's.</summary>
public sealed class BookmarkColumn(CodeEditor editor) : IGutterColumn
{
    private const double StripWidth = 14; // design-rule: drawn
    private const double RibbonWidth = 8; // design-rule: drawn
    private const double RibbonMost = 12; // design-rule: drawn
    private const double RibbonNotch = 3; // design-rule: drawn
    private const double RibbonMargin = 4; // design-rule: drawn
    private const double RibbonLeft = 3; // design-rule: drawn

    /// <summary>Never raised: its width stays, and the editor draws its decorations again as they are set.</summary>
    public event EventHandler? Changed
    {
        add { }
        remove { }
    }

    public double Width(GutterFont font) => StripWidth;

    public void Draw(GutterFrame frame)
    {
        LineOrdered<int> lines = editor.Decorations.BookmarksByLine;
        for (int i = lines.From(frame.First); i < lines.Count && lines.LineOf(i) <= frame.Last; i++)
        {
            int marked = lines.LineOf(i);
            if (frame.IsHidden(marked))
            {
                continue;
            }
            if (editor.Decorations.BookmarkMnemonics.TryGetValue(marked, out char digit))
            {
                DrawDigit(frame, digit, frame.TopOf(marked));
            }
            else
            {
                DrawRibbon(frame, frame.Left + RibbonLeft, frame.TopOf(marked));
            }
        }
    }

    public GutterAnswer Press(GutterPress press) => GutterAnswer.Passed;

    /// <summary>A numbered bookmark's digit, bold in the bookmarks' colour, in the middle of the strip.</summary>
    private static void DrawDigit(GutterFrame frame, char digit, double top)
    {
        TextLine label = frame.Label(digit.ToString(), BrushKeys.Bookmark, bold: true);
        label.Draw(frame.Context, new Point(frame.Left + ((StripWidth - label.WidthIncludingTrailingWhitespace) / 2), top + ((frame.LineHeight - label.Height) / 2)));
    }

    /// <summary>A bookmark's ribbon: a strip with a notch cut from its foot, kept while one of its height is drawn.</summary>
    private static void DrawRibbon(GutterFrame frame, double x, double top)
    {
        double height = Math.Min(frame.LineHeight - RibbonMargin, RibbonMost);
        double y = top + ((frame.LineHeight - height) / 2);
        GutterShape key = new(nameof(DrawRibbon), height);
        if (!frame.TryShape(key, out StreamGeometry? ribbon))
        {
            ribbon = frame.AddShape(key);
            using StreamGeometryContext path = ribbon.Open();
            path.BeginFigure(new Point(0, 0), true);
            path.LineTo(new Point(RibbonWidth, 0));
            path.LineTo(new Point(RibbonWidth, height));
            path.LineTo(new Point(RibbonWidth / 2, height - RibbonNotch));
            path.LineTo(new Point(0, height));
            path.EndFigure(true);
        }
        frame.DrawShape(ribbon, frame.Brush(BrushKeys.Bookmark), null, x, y);
    }
}
