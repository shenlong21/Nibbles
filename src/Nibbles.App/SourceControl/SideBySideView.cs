using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Nibbles.Core.SourceControl;
using Nibbles.Editor;
using Passenger.Editor;
using Passenger.Text;

namespace Nibbles.App.SourceControl;

/// <summary>A diff in two columns, as Passenger's: the lines before at the left, after at the right, level with each other
/// and scrolling as one. Both are read only: editing is the inline view's.</summary>
internal sealed class SideBySideView : Grid
{
    private readonly CodeEditor left;
    private readonly CodeEditor right;
    private IReadOnlyList<DiffLine?> before = [];
    private IReadOnlyList<DiffLine?> after = [];
    private bool following;

    public SideBySideView(string path, EditorLook look)
    {
        ColumnDefinitions = new ColumnDefinitions("*,Auto,*");
        RowDefinitions = new RowDefinitions("Auto,*");
        left = Side(path, look, 0, "Before", row => At(before, row)?.Before);
        right = Side(path, look, 2, "After", row => At(after, row)?.After);
        HairlineSplitter splitter = new() { ResizeDirection = GridResizeDirection.Columns, [ColumnProperty] = 1, [RowSpanProperty] = 2 };
        Children.Add(splitter);
        left.ScrollChanged += (_, _) => Follow(left, right);
        right.ScrollChanged += (_, _) => Follow(right, left);
    }

    /// <summary>What the settings say an editor looks like now.</summary>
    public EditorLook Look
    {
        set
        {
            CodeEditors.Apply(left, value.ForDiff(left.ShowLineNumbers));
            CodeEditors.Apply(right, value.ForDiff(right.ShowLineNumbers));
        }
    }

    /// <summary>The line of the diff in the row the caret is on, of the side with the caret; null where there is none.</summary>
    public DiffLine? Current => left.IsKeyboardFocusWithin
        ? At(before, left.CaretPosition.Line) ?? At(after, left.CaretPosition.Line)
        : At(after, right.CaretPosition.Line) ?? At(before, right.CaretPosition.Line);

    public void Show(IReadOnlyList<DiffLine> diff, string whenEmpty)
    {
        bool first = before.Count == 0;
        Vector scrolled = right.ScrollOffset;
        (before, after) = DiffSides.Of(diff);
        Fill(left, before, DiffKind.Removed, ChangeMarkKind.Deleted, diff.Count == 0 ? whenEmpty : null);
        Fill(right, after, DiffKind.Added, ChangeMarkKind.Added, diff.Count == 0 ? whenEmpty : null);
        if (!first)
        {
            right.ScrollTo(scrolled);
        }
        else if (after.Select((line, row) => (line, row)).FirstOrDefault(each => each.line is null || each.line.Kind != DiffKind.Same).row is var changed and > 0)
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(() => right.GoTo(new TextPosition(Math.Min(changed, right.Document.Snapshot.LineCount - 1), 0)));
        }
    }

    private static DiffLine? At(IReadOnlyList<DiffLine?> lines, int row) => row >= 0 && row < lines.Count ? lines[row] : null;

    private static void Fill(CodeEditor editor, IReadOnlyList<DiffLine?> lines, DiffKind changed, ChangeMarkKind mark, string? whenEmpty)
    {
        editor.Document.Rewrite(0, editor.Document.Snapshot.Length, whenEmpty ?? string.Join('\n', lines.Select(line => line?.Text)));
        editor.SetChangeMarks([.. lines.Select((line, row) => (line, row)).Where(each => each.line?.Kind == changed)
            .Select(each => new Passenger.Text.ChangeMark(each.row, 1, mark))]);
    }

    private CodeEditor Side(string path, EditorLook look, int column, string title, Func<int, int?> number)
    {
        TextBlock name = new() { Text = title, Margin = Insets.Flat, Classes = { StyleClasses.Muted, StyleClasses.Caption }, [ColumnProperty] = column };
        CodeEditor editor = CodeEditors.Create(look.Size);
        CodeEditors.Apply(editor, look.ForDiff(editor.ShowLineNumbers));
        editor.IsReadOnly = true;
        editor.ChangeBackgrounds = true;
        editor.SetGutterColumns([new Numbers(number)], []);
        CodeEditors.Highlight(editor, path);
        SetColumn(editor, column);
        SetRow(editor, 1);
        Children.Add(name);
        Children.Add(editor);
        return editor;
    }

    private void Follow(CodeEditor from, CodeEditor to)
    {
        if (!following)
        {
            following = true;
            to.ScrollTo(from.ScrollOffset);
            following = false;
        }
    }

    /// <summary>Each row's number in its file, in place of the row's own: an empty row has none.</summary>
    private sealed class Numbers(Func<int, int?> number) : IGutterColumn
    {
        public event EventHandler? Changed
        {
            add { }
            remove { }
        }

        public double Width(GutterFont font) => 0;

        public void Draw(GutterFrame frame)
        {
            foreach (GutterLine shown in frame.Lines)
            {
                frame.Cover(shown.Line);
                if (number(shown.Line) is { } value)
                {
                    var label = frame.Label(value.ToString(CultureInfo.InvariantCulture), BrushKeys.LineNumber);
                    label.Draw(frame.Context, new Point(frame.NumbersRight - label.Width, shown.Top));
                }
            }
        }

        public GutterAnswer Press(GutterPress press) => GutterAnswer.Passed;
    }
}
