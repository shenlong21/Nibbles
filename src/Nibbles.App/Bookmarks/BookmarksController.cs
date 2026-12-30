using Nibbles.Core.Files;
using Nibbles.Core.Text;
using Nibbles.Editor;
using Passenger.Text;

namespace Nibbles.App.Bookmarks;

/// <summary>The folder's bookmarks: setting and taking them away on the caret's line, going to them (by digit, or Next and
/// Previous through every file), carrying those of an open file with its text, showing them in the gutter and in the
/// Bookmarks window, and handing them to the session and taking them back. The logic is Core's <see cref="BookmarkList"/>;
/// this ties it to the open editors and the window.</summary>
internal sealed class BookmarksController
{
    private readonly IBookmarksHost host;
    private readonly BookmarksView view;
    private readonly BookmarkList list = new();
    private readonly BookmarkCode code = new();
    private readonly Dictionary<EditorTab, Watched> watched = [];

    public BookmarksController(IBookmarksHost host, BookmarksView view)
    {
        this.host = host;
        this.view = view;
        list.Changed += Changed;
        view.GoToRequested += GoTo;
        view.RemoveRequested += mark => list.Remove(mark);
        view.ToggleRequested += Toggle;
    }

    /// <summary>The bookmarks, as the session keeps them.</summary>
    public IReadOnlyList<KeptBookmark> Kept => list.Kept;

    /// <summary>The bookmarks themselves, which a test reads.</summary>
    public BookmarkList List => list;

    /// <summary>Whether the file in front is saved, so that a bookmark can be set in it.</summary>
    public bool CanToggle => host.ActiveEditor is { IsUntitled: false };

    /// <summary>Whether there is any bookmark to go to.</summary>
    public bool Any => list.All.Count > 0;

    /// <summary>Whether a digit has a bookmark.</summary>
    public bool Has(int digit) => list.Numbered(digit) is not null;

    /// <summary>Takes up the folder's bookmarks: the last folder's go, and a file that is gone from those kept is left out.</summary>
    public void Load(IReadOnlyList<KeptBookmark>? kept)
    {
        list.Clear();
        if (kept is not null)
        {
            list.Restore(kept, File.Exists);
        }
    }

    /// <summary>Takes up the first folder's bookmarks of a window that had none: the folder's come first, then those set
    /// before it, a digit taken by the folder's staying the folder's.</summary>
    public void Adopt(IReadOnlyList<KeptBookmark>? kept)
    {
        IReadOnlyList<KeptBookmark> before = list.Kept;
        Load(kept);
        list.Restore(before, File.Exists);
    }

    /// <summary>Starts carrying an editor's bookmarks with its text, as it opens.</summary>
    public void Watch(EditorTab tab)
    {
        if (tab.IsUntitled || watched.ContainsKey(tab))
        {
            return;
        }
        Watched held = new(tab, this);
        watched[tab] = held;
        Place(tab);
    }

    /// <summary>Lets an editor go, as it closes: its bookmarks stay where its text last carried them.</summary>
    public void Unwatch(EditorTab tab)
    {
        if (watched.Remove(tab, out Watched? held))
        {
            held.Release();
        }
        code.Forget(tab.Path);
    }

    /// <summary>Sets a bookmark on the caret's line, or takes the one there away.</summary>
    public void Toggle()
    {
        if (host.ActiveEditor is { IsUntitled: false } tab)
        {
            list.Toggle(tab.Path, tab.Editor.CaretPosition.Line);
        }
    }

    /// <summary>Sets a digit's bookmark on the caret's line, or takes it away where it is on that line.</summary>
    public void ToggleNumbered(int digit)
    {
        if (host.ActiveEditor is { IsUntitled: false } tab)
        {
            list.ToggleNumbered(tab.Path, tab.Editor.CaretPosition.Line, digit);
        }
    }

    /// <summary>Goes to a digit's bookmark.</summary>
    public void GoToNumbered(int digit)
    {
        if (list.Numbered(digit) is { } mark)
        {
            GoTo(mark);
        }
    }

    /// <summary>Goes to the next bookmark (or the previous, with a negative step) through every file, round past the last.</summary>
    public void Step(int step)
    {
        EditorTab? tab = host.ActiveEditor is { IsUntitled: false } open ? open : null;
        if (list.Next(tab?.Path, tab?.Editor.CaretPosition.Line ?? -1, step) is { } next)
        {
            GoTo(next);
        }
    }

    /// <summary>Goes to a bookmark, opening its file. A file that has gone since is not gone to: its bookmarks are dropped, and
    /// the status bar says so.</summary>
    public void GoTo(Bookmark mark)
    {
        if (!File.Exists(mark.Path))
        {
            string name = Path.GetFileName(mark.Path);
            list.Drop(mark.Path);
            host.Say(BookmarksWords.Gone(name));
            return;
        }
        host.GoTo(new Place(mark.Path, mark.Line + 1, 1));
    }

    /// <summary>A file or folder was moved or renamed: its bookmarks go with it.</summary>
    public void Moved(string from, string to)
    {
        list.Move(from, to);
        code.Forget(from);
    }

    /// <summary>A file or folder was deleted: its bookmarks go.</summary>
    public void Removed(string path)
    {
        list.Drop(path);
        code.Forget(path);
    }

    /// <summary>Lists the bookmarks again, as the window is shown or a file changed on the disk.</summary>
    public void Refresh()
    {
        IReadOnlyDictionary<string, string> apart = NamesApart.Of(list.All.Select(mark => mark.Path), host.Folder);
        view.Show([.. list.All.Select(mark => new BookmarkRow(mark, BookmarksWords.Row(mark.Digit, Path.GetFileName(mark.Path), mark.Line + 1,
            apart.GetValueOrDefault(mark.Path)), CodeOf(mark)))]);
    }

    /// <summary>Gives the file's open editors their bookmarks to show, anchored in the text, and lists them again.</summary>
    private void Changed(string path)
    {
        foreach (EditorTab tab in host.OpenEditors.Where(tab => !tab.IsUntitled && Paths.Same(tab.Path, path)))
        {
            Place(tab);
        }
        Refresh();
    }

    private void Place(EditorTab tab)
    {
        IReadOnlyList<Bookmark> marks = list.In(tab.Path);
        if (watched.TryGetValue(tab, out Watched? held))
        {
            // A line past the text's end is put on its last, which can bring two onto one line.
            IReadOnlyList<(Bookmark Key, int Line)> clamped = held.Anchors.Set(marks.Select(mark => (mark, mark.Line)));
            if (clamped.Count > 0)
            {
                list.Carried(tab.Path, clamped);
                return;
            }
        }
        tab.ShowBookmarks([.. marks.Select(mark => mark.Line).Distinct().Order()],
            marks.Where(mark => mark.Digit is not null).ToDictionary(mark => mark.Line, mark => (char)('0' + mark.Digit!.Value)));
    }

    private string CodeOf(Bookmark mark)
    {
        if (host.OpenEditors.FirstOrDefault(tab => !tab.IsUntitled && Paths.Same(tab.Path, mark.Path)) is { } tab)
        {
            TextSnapshot text = tab.Editor.Document.Snapshot;
            return mark.Line < text.LineCount && text.GetLine(mark.Line).Length <= Limits.HighlightedLine
                ? text.GetLineText(mark.Line).Trim() : string.Empty;
        }
        return code.Of(mark.Path, mark.Line);
    }

    /// <summary>An editor's bookmarks carried by its text: after each edit the lines they moved to are given to the list.</summary>
    private sealed class Watched
    {
        private readonly EditorTab tab;
        private readonly BookmarksController owner;

        public Watched(EditorTab tab, BookmarksController owner)
        {
            this.tab = tab;
            this.owner = owner;
            Anchors = new LineAnchors<Bookmark>(tab.Editor.Document);
            tab.Editor.Document.Changed += Edited;
        }

        public LineAnchors<Bookmark> Anchors { get; }

        public void Release()
        {
            tab.Editor.Document.Changed -= Edited;
            Anchors.Release();
        }

        private void Edited(object? sender, DocumentChangedEventArgs changed)
        {
            IReadOnlyList<(Bookmark Key, int Line)> moved = Anchors.Follow();
            if (moved.Count > 0)
            {
                owner.list.Carried(tab.Path, moved);
                return;
            }
            // What the window shows of a bookmarked line follows its text.
            IReadOnlyList<Bookmark> marks = owner.list.In(tab.Path);
            if (marks.Count > 0 && changed.Edits.Any(edit => marks.Any(mark => mark.Line == changed.After.GetLineFromOffset(Math.Min(edit.Start, changed.After.Length)))))
            {
                owner.Refresh();
            }
        }
    }
}
