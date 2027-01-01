using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;
using Passenger.Editor;
using Passenger.Text;

namespace Nibbles.Editor;

/// <summary>One thing a completion list offers.</summary>
public interface ICompletion
{
    /// <summary>What the typed word is matched against.</summary>
    string Filter { get; }

    /// <summary>Its row, made anew each time (a control has one parent).</summary>
    Control Row();

    /// <summary>The card beside the list while it is chosen, or null.</summary>
    Control? Card();

    /// <summary>Puts it in the text, in place of what was typed of it: <paramref name="start"/> to the caret.</summary>
    void Take(CodeEditor editor, int start, int caret);
}

/// <summary>The list under the word being typed, on the editor's layer. The keys stay in the text: Up, Down, Page Up and
/// Page Down choose, Enter and Tab take the chosen one, Escape leaves, and what is typed narrows the list.</summary>
public sealed class CompletionList
{
    private readonly CodeEditor editor;
    private readonly EditorLayer layer;
    private readonly ListBox rows = new() { Classes = { StyleClasses.Rows, StyleClasses.Popup }, Focusable = false, IsVisible = false };
    private readonly ContentControl beside = new() { IsVisible = false, Focusable = false };
    private IReadOnlyList<ICompletion> all = [];
    private List<ICompletion> shown = [];
    private int start;
    private bool manual;

    /// <summary>Where the word began as the list was placed by it.</summary>
    private Point placed;

    public CompletionList(CodeEditor editor, EditorLayer layer)
    {
        this.editor = editor;
        this.layer = layer;
        rows.MinWidth = Sizes.CompletionLeast;
        layer.Children.Add(rows);
        layer.Children.Add(beside);
        editor.AddHandler(InputElement.KeyDownEvent, OnKey, RoutingStrategies.Tunnel);
        editor.SelectionChanged += (_, _) => Follow();
        // The editor also says so as its folds are read again, a moment after typing stops, with nothing moved.
        editor.ScrollChanged += (_, _) =>
        {
            if (IsOpen && (start > editor.Document.Snapshot.Length || layer.Of(start, 1).Position != placed))
            {
                Close();
            }
        };
        editor.LostFocus += (_, _) => Close();
        layer.DetachedFromVisualTree += (_, _) => Close();
        rows.SelectionChanged += (_, _) => ShowCard();
        rows.AddHandler(InputElement.PointerPressedEvent, OnPressed, RoutingStrategies.Tunnel);
    }

    public bool IsOpen => rows.IsVisible;

    /// <summary>Offers <paramref name="items"/> for the word that begins at <paramref name="from"/>. A list not asked for by
    /// hand closes once the caret is back at that start.</summary>
    public void Open(IReadOnlyList<ICompletion> items, int from, bool asked)
    {
        all = items;
        start = from;
        manual = asked;
        Narrow(opening: true);
    }

    public void Close()
    {
        rows.IsVisible = false;
        beside.IsVisible = false;
        all = [];
        shown = [];
    }

    private void Follow()
    {
        if (IsOpen)
        {
            Narrow(opening: false);
        }
    }

    private void Narrow(bool opening)
    {
        TextSnapshot text = editor.Document.Snapshot;
        int caret = editor.CaretOffset;
        if (caret < start || start > text.Length || (!opening && !manual && caret == start))
        {
            Close();
            return;
        }
        string typed = text.GetText(start, caret - start);
        if (typed.Any(char.IsWhiteSpace))
        {
            Close();
            return;
        }
        ICompletion? chosen = rows.SelectedIndex >= 0 && rows.SelectedIndex < shown.Count ? shown[rows.SelectedIndex] : null;
        // Those that begin with what was typed first, then those that hold it, each in the server's order.
        shown = [.. all.Where(item => item.Filter.Contains(typed, StringComparison.OrdinalIgnoreCase))
            .OrderBy(item => item.Filter.StartsWith(typed, StringComparison.OrdinalIgnoreCase) ? 0 : 1)];
        if (shown.Count == 0)
        {
            Close();
            return;
        }
        rows.ItemsSource = shown.Select(item => new ListBoxItem { Content = item.Row(), Focusable = false, VerticalContentAlignment = VerticalAlignment.Center }).ToList();
        // A row is always chosen, as VS Code's: with nothing typed (an empty line) Enter still takes one.
        rows.SelectedIndex = !opening && chosen is not null && typed.Length == 0 ? Math.Max(0, shown.IndexOf(chosen)) : 0;
        Rect word = layer.Of(start, 1);
        placed = word.Position;
        layer.Place(rows, word, PopupFrame.Wide, Sizes.ListMost);
        rows.ScrollIntoView(rows.SelectedIndex);
        ShowCard();
    }

    private void ShowCard()
    {
        beside.IsVisible = false;
        if (!rows.IsVisible || rows.SelectedIndex < 0 || rows.SelectedIndex >= shown.Count || shown[rows.SelectedIndex].Card() is not { } card)
        {
            return;
        }
        beside.Content = card;
        beside.IsVisible = true;
        Size list = rows.DesiredSize;
        double left = Canvas.GetLeft(rows);
        double right = left + list.Width + Gaps.Hair;
        double room = layer.Bounds.Width - right;
        bool after = room >= Sizes.CompletionLeast || room >= left;
        beside.MaxWidth = Math.Min(PopupFrame.Medium, Math.Max(0, after ? room : left - Gaps.Hair));
        beside.MaxHeight = Math.Max(0, layer.Bounds.Height - Canvas.GetTop(rows));
        beside.Measure(Size.Infinity);
        Canvas.SetLeft(beside, after ? right : Math.Max(0, left - Gaps.Hair - beside.DesiredSize.Width));
        Canvas.SetTop(beside, Canvas.GetTop(rows));
    }

    private void Take(int index)
    {
        if (index < 0 || index >= shown.Count)
        {
            return;
        }
        ICompletion item = shown[index];
        int from = start;
        Close();
        item.Take(editor, from, editor.CaretOffset);
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        if ((e.Source as Avalonia.Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true) is { } item)
        {
            // Taken here, so that the press does not take the keys from the text.
            e.Handled = true;
            Take(rows.IndexFromContainer(item));
        }
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        if (!IsOpen || e.KeyModifiers != KeyModifiers.None)
        {
            return;
        }
        int page = Math.Max(1, (int)(rows.Bounds.Height / ListRow.Height) - 1);
        switch (e.Key)
        {
            case Key.Down:
                Choose((rows.SelectedIndex + 1) % shown.Count);
                break;
            case Key.Up:
                Choose((rows.SelectedIndex - 1 + shown.Count) % shown.Count);
                break;
            case Key.PageDown:
                Choose(Math.Min(shown.Count - 1, rows.SelectedIndex + page));
                break;
            case Key.PageUp:
                Choose(Math.Max(0, rows.SelectedIndex - page));
                break;
            case Key.Enter or Key.Tab:
                Take(rows.SelectedIndex);
                break;
            case Key.Escape:
                Close();
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    private void Choose(int index)
    {
        rows.SelectedIndex = index;
        rows.ScrollIntoView(index);
    }
}
