using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Nibbles.Core.Files;
using Nibbles.Core.Text;
using Passenger.Editor;
using Passenger.Text;

namespace Nibbles.Editor;

/// <summary>The heading lines of the blocks the top of the view is inside, kept at the top as VS Code does.</summary>
public sealed class StickyLines : Border
{
    private const int Most = 5;

    private readonly CodeEditor editor;
    private readonly Gutter gutter;
    private readonly string language;
    private readonly StackPanel lines = new();
    private IReadOnlyList<Fold> folds = [];
    private string shown = string.Empty;

    public StickyLines(CodeEditor editor, Gutter gutter, string path)
    {
        this.editor = editor;
        this.gutter = gutter;
        language = Languages.Extension(path).TrimStart('.');
        IsVisible = false;
        VerticalAlignment = VerticalAlignment.Top;
        BorderThickness = Hairlines.Below;
        ClipToBounds = true;
        this[!BackgroundProperty] = this.GetResourceObservable(BrushKeys.Editor).ToBinding();
        this[!BorderBrushProperty] = this.GetResourceObservable(BrushKeys.PopupBorder).ToBinding();
        Child = lines;
        editor.ScrollChanged += (_, _) => Update();
        // Laid out again, wrapped lines stand elsewhere.
        editor.SizeChanged += (_, _) => Dispatcher.UIThread.Post(Update);
        ActualThemeVariantChanged += (_, _) => Recolour();
        AttachedToVisualTree += (_, _) => EditorTheme.Changed += Recolour;
        DetachedFromVisualTree += (_, _) => EditorTheme.Changed -= Recolour;
    }

    /// <summary>The language the heading lines are coloured in, from the name of the file (its extension, without the dot).</summary>
    public string Language => language;

    private void Recolour()
    {
        shown = string.Empty;
        Update();
    }

    public void SetFolds(IReadOnlyList<Fold> now)
    {
        folds = now;
        shown = string.Empty;
        Update();
    }

    private void Update()
    {
        if (editor.Bounds.Height <= 0)
        {
            return;
        }
        double height = editor.LineHeight;
        // Each line kept covers one of the view's, so the next is judged by the line below those already kept.
        List<Fold> kept = [];
        while (kept.Count < Most && editor.ScrollOffset.Y > 0)
        {
            IReadOnlyList<Fold> enclosing = Folds.Enclosing(folds, LineAt((kept.Count * height) + 1) + 1);
            if (enclosing.Count <= kept.Count)
            {
                break;
            }
            kept.Add(enclosing[kept.Count]);
        }

        // Where the text starts: a row's code stands there, and its number ends where the gutter's do.
        double numbers = editor.PointOf(0).X + editor.ScrollOffset.X;
        string key = $"{string.Join(',', kept.Select(fold => fold.Start))}|{editor.ScrollOffset.X}|{numbers}|{gutter.NumbersRight}|{editor.FontSize}";
        IsVisible = kept.Count > 0;
        if (key == shown)
        {
            return;
        }
        shown = key;
        lines.Children.Clear();
        foreach (Fold fold in kept)
        {
            if (fold.Start <= editor.Document.Snapshot.LineCount)
            {
                lines.Children.Add(Row(fold.Start, height, numbers));
            }
        }
    }

    /// <summary>The line (from zero) whose rows are at a height of the view.</summary>
    private int LineAt(double y)
    {
        TextSnapshot text = editor.Document.Snapshot;
        (int low, int high) = editor.LinesShown;
        high = Math.Min(high, text.LineCount - 1);
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            if (editor.PointOf(text.GetLineStart(middle)).Y <= y)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }
        return low;
    }

    private Control Row(int number, double height, double numbers)
    {
        string text = editor.Document.Snapshot.GetLineText(number - 1);
        TextBlock code = new()
        {
            FontFamily = editor.FontFamily,
            FontSize = editor.FontSize,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(-editor.ScrollOffset.X, 0, 0, 0),
        };
        string tabbed = text.Replace("\t", new string(' ', editor.Indent.TabWidth));
        foreach (var run in CodeColours.Runs(tabbed.Length > 500 ? tabbed[..500] : tabbed, language, ActualThemeVariant))
        {
            code.Inlines!.Add(run);
        }
        TextBlock count = new()
        {
            Text = number.ToString(System.Globalization.CultureInfo.InvariantCulture),
            FontFamily = editor.FontFamily,
            FontSize = editor.FontSize,
            Width = numbers,
            Padding = new Thickness(0, 0, Math.Max(0, numbers - gutter.NumbersRight), 0),
            TextAlignment = TextAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
        };
        count[!TextBlock.ForegroundProperty] = count.GetResourceObservable(BrushKeys.LineNumber).ToBinding();
        DockPanel row = new() { Height = height, Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand) };
        DockPanel.SetDock(count, Dock.Left);
        row.Children.Add(count);
        // A canvas gives its child all the width it asks for, and no height to stand in the middle of: the border gives that.
        row.Children.Add(new Canvas { ClipToBounds = true, Height = height, Children = { new Border { Height = height, Child = code } } });
        row.PointerPressed += (_, e) =>
        {
            e.Handled = true;
            editor.GoTo(new TextPosition(number - 1, 0));
            editor.Focus();
        };
        return row;
    }
}
