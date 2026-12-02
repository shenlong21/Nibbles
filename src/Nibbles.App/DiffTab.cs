using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AvaloniaEdit;
using AvaloniaEdit.Editing;
using AvaloniaEdit.Rendering;
using Nibbles.Core;

namespace Nibbles.App;

/// <summary>An inline diff, read only: the whole file, removed lines in red and added ones in green.</summary>
internal sealed class DiffTab : ITab
{
    private readonly TextEditor editor;
    private IReadOnlyList<DiffLine> lines = [];

    public DiffTab(string path, GitChange change, bool staged, double fontSize, GitStash? stash = null)
    {
        Stash = stash;
        Path = path;
        Change = change;
        Staged = staged;
        editor = new TextEditor { IsReadOnly = true, FontSize = fontSize };
        EditorLook.Apply(editor);
        editor.TextArea.LeftMargins.Insert(0, new Numbers(this));
        editor.TextArea.TextView.Margin = new Thickness(Gaps.Small, 0, 0, 0);
        editor.TextArea.TextView.BackgroundRenderers.Add(new Tints(this));
        EditorLook.Highlight(editor, path);
    }

    public event PropertyChangedEventHandler? PropertyChanged
    {
        add { }
        remove { }
    }

    public string Path { get; }

    public GitChange Change { get; }

    public bool Staged { get; }

    /// <summary>The stash this shows a file of, or null for a change in the working tree.</summary>
    public GitStash? Stash { get; }

    public bool IsDirty => false;

    public string Title => $"{System.IO.Path.GetFileName(Path)} ({(Stash is { } stash ? stash.Name : Staged ? "staged" : "changes")})";

    public Geometry Glyph => FileLook.File(Path).Glyph;

    public IBrush Tint => FileLook.File(Path).Tint;

    public Control View => editor;

    public double FontSize
    {
        set => editor.FontSize = value;
    }

    public void Show(IReadOnlyList<DiffLine> diff, string whenEmpty)
    {
        if (diff.Count > 0 && diff.SequenceEqual(lines))
        {
            return;
        }
        bool first = lines.Count == 0;
        lines = diff;
        editor.Text = diff.Count > 0 ? string.Join('\n', diff.Select(line => line.Text)) : whenEmpty;
        if (first && diff.ToList().FindIndex(line => line.Kind != DiffKind.Same) is var changed and > 0)
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(() => editor.ScrollToLine(changed + 1));
        }
        editor.TextArea.TextView.Redraw();
    }

    private DiffLine? Line(int number) => number >= 1 && number <= lines.Count ? lines[number - 1] : null;

    private sealed class Tints(DiffTab tab) : IBackgroundRenderer
    {
        private static readonly IBrush Added = Brush.Parse("#332BA676");
        private static readonly IBrush Removed = Brush.Parse("#33E0566A");

        public KnownLayer Layer => KnownLayer.Background;

        public void Draw(TextView textView, DrawingContext drawingContext)
        {
            if (!textView.VisualLinesValid)
            {
                return;
            }
            foreach (VisualLine visual in textView.VisualLines)
            {
                if (tab.Line(visual.FirstDocumentLine.LineNumber) is { Kind: not DiffKind.Same } line)
                {
                    drawingContext.FillRectangle(line.Kind == DiffKind.Added ? Added : Removed,
                        new Rect(0, visual.VisualTop - textView.VerticalOffset, textView.Bounds.Width, visual.Height));
                }
            }
        }
    }

    /// <summary>Each line's number before and after, and its sign, so that colour is not the only difference.</summary>
    private sealed class Numbers(DiffTab tab) : AbstractMargin
    {
        protected override Size MeasureOverride(Size availableSize) => new(Text("00000 00000 +").Width + 14, 0);

        protected override void OnTextViewChanged(TextView? oldTextView, TextView? newTextView)
        {
            base.OnTextViewChanged(oldTextView, newTextView);
            if (newTextView is not null)
            {
                newTextView.VisualLinesChanged += (_, _) => InvalidateVisual();
            }
        }

        public override void Render(DrawingContext context)
        {
            if (TextView is not { VisualLinesValid: true } view)
            {
                return;
            }
            foreach (VisualLine visual in view.VisualLines)
            {
                if (tab.Line(visual.FirstDocumentLine.LineNumber) is not { } line)
                {
                    continue;
                }
                char sign = line.Kind switch { DiffKind.Added => '+', DiffKind.Removed => '-', _ => ' ' };
                context.DrawText(
                    Text(string.Create(CultureInfo.InvariantCulture, $"{line.Before,5} {line.After,5} {sign}")),
                    new Point(8, visual.VisualTop - view.VerticalOffset));
            }
        }

        private FormattedText Text(string text) => new(
            text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(GetValue(Avalonia.Controls.Documents.TextElement.FontFamilyProperty)),
            GetValue(Avalonia.Controls.Documents.TextElement.FontSizeProperty),
            this.TryFindResource("LineNumberBrush", ActualThemeVariant, out object? found) ? found as IBrush : Brushes.Gray);
    }
}
