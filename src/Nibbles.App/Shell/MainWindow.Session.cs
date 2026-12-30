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
    private bool restoring;

    /// <summary>The one session, the owner's.</summary>
    private Session Session => owner.Session;

    /// <summary>For a test: takes up another session in the owner's place of the one it has.</summary>
    internal void Restore(Session from, bool tabs = true)
    {
        owner.Session = from;
        Restore(tabs);
    }

    /// <summary>Takes up the window's layout and, where <paramref name="tabs"/> holds, the folder's tabs as they were left.</summary>
    public void Restore(bool tabs = true)
    {
        WindowLayout layout = Session.Layout;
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
        if (Folder is null)
        {
            // Its untitled files come back as tabs, with the Welcome page still in front.
            restoring = true;
            tabBar.RestoreUntitled();
            restoring = false;
            ShowActive();
        }
        else if (tabs)
        {
            RestoreTabs();
        }
        else
        {
            ShowActive();
        }
    }

    /// <summary>Brings back the folder's tabs. With <paramref name="adding"/> (a window given its first folder) they are
    /// added after those open: one open already is left as it is, and the tab in front stays there, or with none the
    /// folder's comes forward.</summary>
    private void RestoreTabs(bool adding = false)
    {
        ITab? front = adding ? tabBar.Selected : null;
        if (Session.For(Folder) is not { } state)
        {
            tabBar.RestoreUntitled();
            return;
        }
        restoring = true;
        foreach (OpenTab open in state.Tabs)
        {
            if (File.Exists(open.Path) && !(adding && tabBar.All.OfType<EditorTab>().Any(tab => Paths.Same(tab.Path, open.Path))))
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
        if ((front ?? tabBar.All.OfType<EditorTab>().FirstOrDefault(tab => tab.Path == state.Active)) is { } active)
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
        FolderState state = new(open, Active is { IsUntitled: false, IsRemote: false } ? Active.Path : null, bookmarks.Kept, recentFiles.Kept);
        bool normal = WindowState == WindowState.Normal;
        // A minimized window has no layout worth keeping: it would lose "maximized".
        WindowLayout? layout = WindowState == WindowState.Minimized ? null : new WindowLayout(
            // A maximized window keeps the size it goes back to.
            normal ? Bounds.Width : Session.Layout.Width,
            normal ? Bounds.Height : Session.Layout.Height,
            WindowState == WindowState.Maximized,
            tools.SideWidth,
            tools.SideShown,
            tools.BottomHeight,
            tools.RightWidth,
            tools.OpenSide,
            tools.Moved);
        owner.Remember(this, state, layout);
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
