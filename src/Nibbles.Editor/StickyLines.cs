using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using AvaloniaEdit;
using Nibbles.Core.Files;
using Nibbles.Core.Text;

namespace Nibbles.Editor;

/// <summary>The heading lines of the blocks the top of the view is inside, kept at the top as VS Code does.</summary>
public sealed class StickyLines : Border
{
    private const int Most = 5;

    private readonly TextEditor editor;
    private readonly Gutter gutter;
    private readonly string language;
    private readonly StackPanel lines = new();
    private IReadOnlyList<Fold> folds = [];
    private string shown = string.Empty;

    public StickyLines(TextEditor editor, Gutter gutter, string path)
    {
        (this.editor, this.gutter) = (editor, gutter);
        language = Languages.Extension(path).TrimStart('.');
        IsVisible = false;
        VerticalAlignment = VerticalAlignment.Top;
        BorderThickness = Hairlines.Below;
        ClipToBounds = true;
        this[!BackgroundProperty] = this.GetResourceObservable(BrushKeys.Editor).ToBinding();
        this[!BorderBrushProperty] = this.GetResourceObservable(BrushKeys.PopupBorder).ToBinding();
        Child = lines;
        editor.TextArea.TextView.ScrollOffsetChanged += (_, _) => Update();
        editor.TextArea.TextView.VisualLinesChanged += (_, _) => Update();
        ActualThemeVariantChanged += (_, _) => Recolour();
        AttachedToVisualTree += (_, _) => EditorTheme.Changed += Recolour;
        DetachedFromVisualTree += (_, _) => EditorTheme.Changed -= Recolour;
    }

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
        var view = editor.TextArea.TextView;
        if (!view.VisualLinesValid || view.VisualLines.Count == 0)
        {
            return;
        }
        // Each line kept covers one of the view's, so the next is judged by the line below those already kept.
        List<Fold> kept = [];
        while (kept.Count < Most)
        {
            double y = view.ScrollOffset.Y + (kept.Count * view.DefaultLineHeight) + 1;
            if (view.GetVisualLineFromVisualTop(y)?.FirstDocumentLine.LineNumber is not { } under)
            {
                break;
            }
            IReadOnlyList<Fold> enclosing = Folds.Enclosing(folds, under);
            if (enclosing.Count <= kept.Count)
            {
                break;
            }
            kept.Add(enclosing[kept.Count]);
        }

        string key = $"{string.Join(',', kept.Select(fold => fold.Start))}|{view.ScrollOffset.X}|{gutter.Bounds.Width}|{editor.FontSize}";
        IsVisible = kept.Count > 0;
        if (key == shown)
        {
            return;
        }
        shown = key;
        lines.Children.Clear();
        foreach (Fold fold in kept)
        {
            if (fold.Start <= editor.Document.LineCount)
            {
                lines.Children.Add(Row(fold.Start, view.DefaultLineHeight, view.ScrollOffset.X));
            }
        }
    }

    private Control Row(int number, double height, double scrolled)
    {
        var line = editor.Document.GetLineByNumber(number);
        string text = editor.Document.GetText(line);
        TextBlock code = new()
        {
            FontFamily = editor.FontFamily,
            FontSize = editor.FontSize,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(Gaps.Small - scrolled, 0, 0, 0),
        };
        string tabbed = text.Replace("\t", new string(' ', editor.Options.IndentationSize));
        foreach (var run in CodeColours.Runs(tabbed.Length > 500 ? tabbed[..500] : tabbed, language,
            ActualThemeVariant))
        {
            code.Inlines!.Add(run);
        }
        TextBlock count = new()
        {
            Text = number.ToString(System.Globalization.CultureInfo.InvariantCulture),
            FontFamily = editor.FontFamily,
            FontSize = editor.FontSize,
            Width = gutter.Bounds.Width,
            Padding = new Thickness(0, 0, Gaps.Page, 0),
            TextAlignment = TextAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
        };
        count[!TextBlock.ForegroundProperty] = count.GetResourceObservable(BrushKeys.LineNumber).ToBinding();
        DockPanel row = new() { Height = height, Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand) };
        DockPanel.SetDock(count, Dock.Left);
        row.Children.Add(count);
        row.Children.Add(new Canvas { ClipToBounds = true, Height = height, Children = { code } });
        row.PointerPressed += (_, e) =>
        {
            e.Handled = true;
            editor.CaretOffset = line.Offset;
            editor.ScrollTo(number, 1);
            editor.TextArea.Focus();
        };
        return row;
    }
}
