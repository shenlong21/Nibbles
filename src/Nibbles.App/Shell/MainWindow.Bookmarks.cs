using Nibbles.App.Bookmarks;
using Nibbles.App.Explorer;
using Nibbles.Core.Text;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as the bookmarks see it (<see cref="IBookmarksHost"/>), and what the other features tell them: a file
/// opened or closed (<see cref="ITabsHost"/>), moved or deleted by the Explorer (<see cref="IExplorerHost"/>).</summary>
internal sealed partial class MainWindow : IBookmarksHost
{
    private readonly BookmarksController bookmarks;

    /// <summary>The folder's bookmarks, which the tests read and the window's commands use.</summary>
    internal BookmarksController BookmarkWork => bookmarks;

    EditorTab? IBookmarksHost.ActiveEditor => Active;

    IEnumerable<EditorTab> IBookmarksHost.OpenEditors => tabBar.All.OfType<EditorTab>();

    string IBookmarksHost.Folder => Folder;

    /// <summary>A jump, so that Back returns from it.</summary>
    void IBookmarksHost.GoTo(Place place) => JumpTo(place.File, place.Line, place.Column, 0);

    void IBookmarksHost.Say(string text) => StatusBar.Said = text;

    void ITabsHost.Closed(EditorTab tab) => bookmarks.Unwatch(tab);

    void IExplorerHost.Moved(string from, string to) => bookmarks.Moved(from, to);

    void IExplorerHost.Removed(string path) => bookmarks.Removed(path);

    /// <summary>Takes up the open folder's bookmarks from the session, the last folder's left behind.</summary>
    private void LoadBookmarks() => bookmarks.Load(session.For(Folder)?.Bookmarks);
}
