using Nibbles.App.Docking;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Nibbles.Core.Files;
using Nibbles.Editor;
using Nibbles.Core.State;

namespace Nibbles.App.Shell;

/// <summary>Bringing back what was open, and the Markdown preview's switch.</summary>
internal sealed partial class MainWindow
{
    public static readonly string SessionFile = DataFolder.Of("session.json");

    private Session session = new();
    private bool restoring;

    /// <summary>The window a start opens: "nibbles &lt;folder&gt;" opens the folder; "nibbles &lt;file&gt;" opens its folder and
    /// the file; "nibbles" alone opens the folder last left while "Reopen the last folder" holds, with its tabs, else the home
    /// folder with the Welcome page in front (what that folder had open before is not brought back).</summary>
    internal static MainWindow Start(Settings settings, Session session, string? given, string home)
    {
        bool isFile = given is not null && File.Exists(given);
        string folder = StartFolder.Choose(given, isFile, session.LastFolder, settings.ReopenLastFolder, home);
        MainWindow window = new(settings, folder);
        window.Restore(session, StartFolder.RestoresTabs(given, settings.ReopenLastFolder));
        if (isFile)
        {
            window.OpenFile(given!);
        }
        return window;
    }

    /// <summary>Takes up the window's layout and, where <paramref name="tabs"/> holds, the folder's tabs as they were left.</summary>
    public void Restore(Session from, bool tabs = true)
    {
        session = from;
        WindowLayout layout = from.Layout;
        Width = Math.Clamp(layout.Width, MinWidth, Sizes.WindowMost);
        Height = Math.Clamp(layout.Height, MinHeight, Sizes.WindowMost);
        if (layout.Maximized)
        {
            WindowState = WindowState.Maximized;
        }
        tools.SideWidth = layout.SideWidth;
        tools.RightWidth = layout.RightWidth;
        tools.BottomHeight = layout.TerminalHeight;
        // Where the windows were moved to, over the theme's places.
        tools.Restore(layout.Moved);
        // The windows that stood in the sides and were open, and no others.
        if (layout.Open is { Count: > 0 } open)
        {
            foreach (ToolWindow window in tools.All.Where(window => ToolHost.IsSide(tools.SpotOfWindow(window.Id))))
            {
                if (open.Contains(window.Id))
                {
                    // A bottom window's view (the terminal) is put there without what it does when it comes: it would take the keys.
                    if (window.Place == ToolPlace.Bottom)
                    {
                        tools.Place(window.Id, true);
                    }
                    else
                    {
                        tools.Show(window.Id);
                    }
                }
                else
                {
                    tools.Close(window.Id);
                }
            }
        }
        if (!layout.SideShown)
        {
            tools.ShowSide(false);
        }
        // The folder's bookmarks and recent files come back whether or not its tabs do.
        LoadBookmarks();
        LoadRecentFiles();
        if (tabs)
        {
            RestoreTabs();
        }
        else
        {
            ShowActive();
        }
    }

    private void RestoreTabs()
    {
        if (session.For(Folder) is not { } state)
        {
            tabBar.RestoreUntitled();
            return;
        }
        restoring = true;
        foreach (OpenTab open in state.Tabs)
        {
            if (File.Exists(open.Path))
            {
                OpenFile(open.Path);
                if (Active is { } tab && string.Equals(tab.Path, open.Path, Paths.Comparison))
                {
                    tab.Editor.CaretOffset = open.Caret;
                    tab.Previewing = open.Preview && tab.IsMarkdown;
                    tab.ScrollToCaretWhenShown();
                    tab.Pinned = open.Pinned;
                }
            }
        }
        tabBar.RestoreUntitled();
        restoring = false;
        if (tabBar.All.OfType<EditorTab>().FirstOrDefault(tab => tab.Path == state.Active) is { } active)
        {
            tabBar.Selected = active;
        }
        ShowActive();
    }

    private void RememberSession()
    {
        // Until the window is up its size reads as nothing, and the session read at the start is not yet taken up.
        if (restoring || !IsLoaded)
        {
            return;
        }
        // A server's page and its files are never kept: coming back would log in at the start without being asked.
        List<OpenTab> open = [.. LocalEditors.Where(tab => !tab.IsUntitled).Select(tab => new OpenTab(tab.Path, tab.Editor.CaretOffset, tab.Previewing, tab.Pinned))];
        session.Remember(Folder, new FolderState(open, Active is { IsUntitled: false, IsRemote: false } ? Active.Path : null, bookmarks.Kept, recentFiles.Kept));
        bool normal = WindowState == WindowState.Normal;
        session.Layout = new WindowLayout(
            // A maximized window keeps the size it goes back to.
            normal ? Bounds.Width : session.Layout.Width,
            normal ? Bounds.Height : session.Layout.Height,
            WindowState == WindowState.Maximized,
            tools.SideWidth,
            tools.SideShown,
            tools.BottomHeight,
            tools.RightWidth,
            tools.OpenSide,
            tools.Moved);
        try
        {
            session.Save(SessionFile);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // Another window may be writing it; the next time will do.
        }
    }

    private void TogglePreview()
    {
        if (Active is not { IsMarkdown: true } tab)
        {
            return;
        }
        tab.Previewing = !tab.Previewing;
        ShowPreviewButton();
        tab.Focus();
    }

    private void ShowPreviewButton()
    {
        PreviewButton.IsVisible = Active?.IsMarkdown == true;
        PreviewButton.Content = Active?.Previewing == true ? "Source" : "Preview";
    }

    private void OnTogglePreview(object? sender, RoutedEventArgs e) => TogglePreview();
}
