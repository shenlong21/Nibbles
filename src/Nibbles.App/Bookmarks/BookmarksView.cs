using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Nibbles.Core.Text;

namespace Nibbles.App.Bookmarks;

/// <summary>A bookmark as the window lists it: what its row says (its digit, its file and line, the folder that tells it
/// from a file of the same name), the code on its line, and its whole path for the tip.</summary>
internal sealed record BookmarkRow(Bookmark Mark, string Title, string Code)
{
    public string Path => Mark.Path;
}

/// <summary>The Bookmarks window, as Passenger's: one row for each bookmark in the order they were set, the file's icon, its
/// name and line (a numbered one's digit before it) and the line's code, muted, which is cut first as the window narrows.
/// Enter or a double click goes there; Delete and the row's menu remove it. With none, it says what shows here and offers
/// Toggle Bookmark. It does no work of its own: the <see cref="BookmarksController"/> fills it and hears what is chosen.</summary>
internal sealed class BookmarksView : PanelView
{
    private readonly ListBox list = new() { Classes = { StyleClasses.Rows }, Background = Brushes.Transparent };
    private readonly EmptyState empty = new();
    private IReadOnlyList<BookmarkRow> rows = [];

    public BookmarksView()
    {
        list.ItemTemplate = new FuncDataTemplate<BookmarkRow>((row, _) => row is null ? new Panel() : Row(row));
        ListKeys.Act(list, new ListActs { Open = GoToChosen, Remove = RemoveChosen });
        Children.Add(new Panel { Children = { empty, list } });
    }

    /// <summary>The rows listed.</summary>
    public IReadOnlyList<BookmarkRow> Rows => rows;

    /// <summary>The list, which holds the chosen row and its keys.</summary>
    public ListBox List => list;

    /// <summary>Raised to go to a bookmark.</summary>
    public event Action<Bookmark>? GoToRequested;

    /// <summary>Raised to take a bookmark away.</summary>
    public event Action<Bookmark>? RemoveRequested;

    /// <summary>Raised to set a bookmark on the caret's line, from the empty window's link.</summary>
    public event Action? ToggleRequested;

    /// <summary>Lists the bookmarks, keeping the chosen one chosen, or the place it was in once it is gone.</summary>
    public void Show(IReadOnlyList<BookmarkRow> shown)
    {
        int at = list.SelectedIndex;
        Bookmark? chosen = (list.SelectedItem as BookmarkRow)?.Mark;
        rows = shown;
        list.ItemsSource = shown;
        int now = chosen is null ? -1 : shown.ToList().FindIndex(row => row.Mark == chosen);
        list.SelectedIndex = now >= 0 ? now : at >= 0 && shown.Count > 0 ? Math.Min(at, shown.Count - 1) : -1;
        empty.Say(BookmarksWords.Empty, BookmarksWords.Toggle, () => ToggleRequested?.Invoke());
        empty.IsVisible = shown.Count == 0;
        // The list would cover the words and their link, and take the click meant for it.
        list.IsVisible = shown.Count > 0;
    }

    private void GoToChosen()
    {
        if (list.SelectedItem is BookmarkRow row)
        {
            GoToRequested?.Invoke(row.Mark);
        }
    }

    private void RemoveChosen()
    {
        if (list.SelectedItem is BookmarkRow row)
        {
            RemoveRequested?.Invoke(row.Mark);
        }
    }

    /// <summary>A row: the file's icon, its title and the line's code as the row's detail, the whole path as its tip.</summary>
    private DockPanel Row(BookmarkRow row)
    {
        (Geometry glyph, IBrush tint) = FileLook.File(row.Path);
        DockPanel panel = ListRow.Content(glyph, tint, row.Title, row.Code, detailIsCode: true);
        panel.ContextMenu = new ContextMenu
        {
            Items =
            {
                ListMenus.Item(BookmarksWords.GoTo, () => GoToRequested?.Invoke(row.Mark)),
                ListMenus.Remove(BookmarksWords.Remove, () => RemoveRequested?.Invoke(row.Mark)),
            },
        };
        Tips.Text(panel, row.Path);
        return panel;
    }
}
