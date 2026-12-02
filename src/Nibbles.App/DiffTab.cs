using System.ComponentModel;
using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AvaloniaEdit;
using Avalonia.Threading;
using AvaloniaEdit.Document;
using AvaloniaEdit.Editing;
using AvaloniaEdit.Rendering;
using Nibbles.Core;

namespace Nibbles.App;

/// <summary>An inline diff: the whole file, removed lines in red and added ones in green. The changes of the working tree can
/// be edited in place (the removed lines, which are not in the file, cannot) and are saved to the file; staged changes and a
/// stash's are read only.</summary>
internal sealed class DiffTab : ITab
{
    private readonly TextEditor editor;
    private readonly Panel host = new DockPanel();
    private readonly Banner banner = new();
    private readonly DispatcherTimer autosave = new() { Interval = Timing.Autosave };
    private List<DiffLine> lines = [];
    private TextFile? file;
    private bool loading;
    private bool dirty;

    public DiffTab(string path, GitChange change, bool staged, double fontSize, GitStash? stash = null)
    {
        Stash = stash;
        Path = path;
        Change = change;
        Staged = staged;
        editor = new TextEditor { IsReadOnly = !CanEdit, FontSize = fontSize };
        EditorLook.Apply(editor);
        editor.TextArea.LeftMargins.Insert(0, new Numbers(this));
        editor.TextArea.TextView.Margin = new Thickness(Gaps.Small, 0, 0, 0);
        editor.TextArea.TextView.BackgroundRenderers.Add(new Tints(this));
        EditorLook.Highlight(editor, path);
        editor.TextArea.ReadOnlySectionProvider = new RemovedLines(this);
        editor.Document.Changing += OnChanging;
        editor.LostFocus += (_, _) => Save();
        autosave.Tick += (_, _) => Save();
        host.Children.Add(banner);
        host.Children.Add(editor);
        ShowBanner();
    }

    /// <summary>Raised when the Open file button is pressed: the file, and the line in it the caret is on (from one).</summary>
    public event Action<string, int>? OpenFileRequested;

    /// <summary>Whether the text can be edited here: only the working tree's changes to a file that is there.</summary>
    public bool CanEdit => Stash is null && !Staged && Change.Letter != 'D' && File.Exists(Path);

    private void ShowBanner()
    {
        string text = Stash is not null ? "This is what the stash holds, and it cannot be edited."
            : Staged ? "Staged changes cannot be edited here. Unstage them, or open the file."
            : !CanEdit ? "This file is not in the folder any more."
            : "You can edit the lines that are in the file here: the changes are saved as you type.";
        banner.Show(text, BannerKind.Notice, [.. File.Exists(Path)
            ? [("Open file", (Action)(() => OpenFileRequested?.Invoke(Path, CaretLine())))]
            : Array.Empty<(string, Action)>()]);
    }

    /// <summary>The line of the file the caret is on: the diff's own numbering counts the removed lines.</summary>
    private int CaretLine()
    {
        for (int number = editor.TextArea.Caret.Line; number >= 1; number--)
        {
            if (Line(number)?.After is { } after)
            {
                return after;
            }
        }
        return 1;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Path { get; }

    public GitChange Change { get; }

    public bool Staged { get; }

    /// <summary>The stash this shows a file of, or null for a change in the working tree.</summary>
    public GitStash? Stash { get; }

    public bool IsDirty => dirty;

    public string Title => $"{System.IO.Path.GetFileName(Path)} ({(Stash is { } stash ? stash.Name : Staged ? "staged" : "changes")})";

    public Geometry Glyph => FileLook.File(Path).Glyph;

    public IBrush Tint => FileLook.File(Path).Tint;

    public Control View => host;

    public double FontSize
    {
        set => editor.FontSize = value;
    }

    public void Show(IReadOnlyList<DiffLine> diff, string whenEmpty)
    {
        // What was typed since the last save is the newer text: the next save brings a fresh diff.
        if (dirty || (diff.Count > 0 && diff.SequenceEqual(lines)))
        {
            return;
        }
        bool first = lines.Count == 0;
        lines = [.. diff];
        string text = diff.Count > 0 ? string.Join('\n', diff.Select(line => line.Text)) : whenEmpty;
        int caretLine = editor.TextArea.Caret.Line, caretColumn = editor.TextArea.Caret.Column;
        double scrolled = editor.VerticalOffset;
        loading = true;
        editor.IsReadOnly = !CanEdit || diff.Count == 0;
        editor.Document.Replace(0, editor.Document.TextLength, text);
        editor.Document.UndoStack.ClearAll();
        loading = false;
        LoadFile();
        if (first)
        {
            if (diff.ToList().FindIndex(line => line.Kind != DiffKind.Same) is var changed and > 0)
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() => editor.ScrollToLine(changed + 1));
            }
        }
        else
        {
            // The text was replaced under the user's caret: it goes back to where it was.
            editor.TextArea.Caret.Position = new TextViewPosition(Math.Min(caretLine, editor.Document.LineCount), caretColumn);
            editor.ScrollToVerticalOffset(scrolled);
        }
        ShowBanner();
        editor.TextArea.TextView.Redraw();
    }

    /// <summary>Reads the file as it is, to write the edits over: it keeps the encoding and tells if it was changed meanwhile.</summary>
    private void LoadFile()
    {
        file = null;
        if (!CanEdit)
        {
            return;
        }
        try
        {
            (file, _) = TextFile.Load(Path);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            editor.IsReadOnly = true;
        }
    }

    /// <summary>Keeps the list of lines in step with the text as it is edited: the lines a change touches are one set of new
    /// lines, which count as added until the diff is read afresh.</summary>
    private void OnChanging(object? sender, DocumentChangeEventArgs e)
    {
        if (loading || !CanEdit)
        {
            return;
        }
        var document = editor.Document;
        int first = document.GetLineByOffset(e.Offset).LineNumber;
        int last = document.GetLineByOffset(Math.Min(e.Offset + e.RemovalLength, document.TextLength)).LineNumber;
        int inserted = e.InsertedText.Text.Count(c => c == '\n');
        if (first - 1 < lines.Count)
        {
            lines.RemoveRange(first - 1, Math.Min(last - first + 1, lines.Count - first + 1));
        }
        for (int i = 0; i <= inserted; i++)
        {
            lines.Insert(Math.Min(first - 1 + i, lines.Count), new DiffLine(DiffKind.Added, string.Empty, null, null));
        }
        dirty = true;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsDirty)));
        autosave.Stop();
        autosave.Start();
    }

    /// <summary>Writes the edits to the file: the lines of the diff that are in it, in the file's own line endings.</summary>
    public void Save()
    {
        autosave.Stop();
        if (!dirty || file is null)
        {
            return;
        }
        var document = editor.Document;
        List<string> kept = [];
        for (int number = 1; number <= document.LineCount; number++)
        {
            if (Line(number)?.Kind != DiffKind.Removed)
            {
                kept.Add(document.GetText(document.GetLineByNumber(number)).TrimEnd('\r'));
            }
        }
        string original;
        try
        {
            original = File.ReadAllText(Path);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            banner.Show($"Could not read the file: {failed.Message}", BannerKind.Warning);
            return;
        }
        string newLine = original.Contains("\r\n") ? "\r\n" : "\n";
        string text = string.Join(newLine, kept) + (original.EndsWith('\n') ? newLine : string.Empty);
        try
        {
            if (file.Save(text) == SaveResult.Saved)
            {
                dirty = false;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsDirty)));
            }
            else
            {
                banner.Show("This file was changed outside Nibbles, so these edits are not saved. Close this tab and open the change again.",
                    BannerKind.Warning);
            }
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or EncoderFallbackException)
        {
            banner.Show($"Could not save: {failed.Message}", BannerKind.Warning);
        }
    }

    /// <summary>Stops saving, for a tab that is being closed.</summary>
    public void Abandon() => autosave.Stop();

    /// <summary>The removed lines are not in the file, so they are not for editing: nothing is typed into them or taken out.</summary>
    private sealed class RemovedLines(DiffTab tab) : IReadOnlySectionProvider
    {
        public bool CanInsert(int offset)
        {
            var document = tab.editor.Document;
            if (offset < 0 || offset > document.TextLength)
            {
                return true;
            }
            DocumentLine line = document.GetLineByOffset(offset);
            return tab.Line(line.LineNumber)?.Kind != DiffKind.Removed;
        }

        public IEnumerable<ISegment> GetDeletableSegments(ISegment segment)
        {
            var document = tab.editor.Document;
            int start = segment.Offset, end = segment.EndOffset;
            int from = start;
            // Each removed line inside the span, with its line break, is cut out of what may be deleted.
            for (int number = document.GetLineByOffset(Math.Min(start, document.TextLength)).LineNumber;
                 number <= document.GetLineByOffset(Math.Min(end, document.TextLength)).LineNumber; number++)
            {
                if (tab.Line(number)?.Kind != DiffKind.Removed)
                {
                    continue;
                }
                DocumentLine line = document.GetLineByNumber(number);
                int lineStart = line.Offset, lineEnd = line.EndOffset + line.DelimiterLength;
                if (lineStart > from)
                {
                    yield return new SimpleSegment(from, Math.Min(lineStart, end) - from);
                }
                from = Math.Max(from, lineEnd);
            }
            if (from < end)
            {
                yield return new SimpleSegment(from, end - from);
            }
        }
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
