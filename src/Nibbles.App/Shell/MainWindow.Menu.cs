using System.ComponentModel;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Nibbles.App.Bookmarks;
using Nibbles.App.Preferences;
using static Nibbles.Ui.ListMenus;

namespace Nibbles.App.Shell;

/// <summary>The menu behind the title bar's button, laid out as Passenger's, and what only it reaches.</summary>
internal sealed partial class MainWindow
{
    private void StartMenu()
    {
        // Built before it is shown, so that it says what can be done now.
        MenuButton.Click += (_, _) => BuildMenu().ShowAt(MenuButton);
    }

    internal MenuFlyout BuildMenu()
    {
        Actions a = actions;
        MenuFlyout menu = new() { Placement = PlacementMode.BottomEdgeAlignedLeft };
        menu.Items.Add(Sub("File",
            Entry(a.NewUntitled), Entry(a.NewFile), Entry(a.OpenFolder), Entry(a.OpenFile), RecentFoldersMenu(), Entry(a.Clone), Entry(a.NewWindow),
            null,
            Entry(a.Save), Entry(a.SaveAll), Entry(a.CloseTab), Entry(a.CloseAll), Entry(a.ReopenClosed),
            null,
            Entry(a.Settings), Entry(a.Exit)));
        menu.Items.Add(Sub("Edit",
            Entry(a.Undo), Entry(a.Redo),
            null,
            Entry(a.Cut), Entry(a.Copy), Entry(a.Paste), Entry(a.PasteFromHistory), Entry(a.PasteAsPlainText), Entry(a.SelectAll),
            null,
            Entry(a.Find), Entry(a.Replace), Entry(a.FindInSelection), Entry(a.FindWordAtCaret), Entry(a.FindWordAtCaretBack), Entry(a.FindInFiles), Entry(a.ReplaceInFiles),
            null,
            Sub("Lines",
                Entry(a.MoveLineUp), Entry(a.MoveLineDown), Entry(a.DuplicateLine), Entry(a.DeleteLine), Entry(a.JoinLines),
                null,
                Entry(a.NewLineBelow), Entry(a.NewLineAbove), Entry(a.DeleteToLineEnd), Entry(a.DeleteToLineStart),
                null,
                Entry(a.ToggleCase)),
            Sub("Selection",
                Entry(a.NextOccurrence), Entry(a.AllOccurrences), Entry(a.CaretAbove), Entry(a.CaretBelow),
                null,
                Entry(a.ColumnMode))));
        menu.Items.Add(Sub("View",
            Entry(a.Explorer), Entry(a.Git), Entry(a.Connections), Entry(a.Structure), Entry(a.LocalHistory), Entry(a.FindWindow), Entry(a.Terminal), Entry(a.Problems), Entry(a.SidePanel), Entry(a.MaximisePanel), Entry(a.HideAllPanels), Entry(a.ResetLayout),
            null,
            Entry(a.WordWrap),
            Entry(a.Whitespace), Entry(a.ZoomIn), Entry(a.ZoomOut), Entry(a.ZoomReset),
            null,
            Entry(a.CommandPalette), Entry(a.MarkdownPreview)));
        menu.Items.Add(Sub("Navigate",
            Entry(a.Back), Entry(a.Forward), Entry(a.LastEdit),
            Sub(BookmarksWords.Title, Entry(a.ToggleBookmark), Entry(a.NextBookmark), Entry(a.PreviousBookmark), null, Entry(a.ShowBookmarks)),
            null,
            Entry(a.GoToSymbol), Entry(a.FindUsages),
            Entry(a.GoToFile), Entry(a.RecentFiles), Entry(a.GoToLine), Entry(a.MatchBracket),
            null,
            Entry(a.NextUsage), Entry(a.PreviousUsage), Entry(a.MethodDown), Entry(a.MethodUp),
            null,
            Entry(a.NextProblem), Entry(a.PreviousProblem),
            null,
            Entry(a.SwitchTab), Entry(a.NextTab), Entry(a.PreviousTab)));
        menu.Items.Add(Sub("Code",
            Entry(a.QuickInfo), Entry(a.Complete), Entry(a.GoToDefinition), Entry(a.RenameSymbol), Entry(a.FormatDocument),
            null,
            FoldingMenu(),
            null,
            Entry(a.LineComment), Entry(a.BlockComment)));
        menu.Items.Add(Sub("Run", Entry(a.RunScript)));
        menu.Items.Add(Sub("Tools",
            Entry(a.NewTerminal), Entry(a.NewPowerShell), Entry(a.NewGitBash),
            null,
            Entry(a.NewConnection)));
        menu.Items.Add(Sub("Git",
            Entry(a.Commit), Entry(a.CommitAndPush), Entry(a.Fetch), Entry(a.Pull), Entry(a.Push),
            null,
            Entry(a.StashAll), Entry(a.PopStash),
            Entry(a.DiscardChange), Entry(a.FileHistory),
            null,
            Entry(a.NewBranch), Entry(a.Branches),
            null,
            Entry(a.Clone)));
        menu.Items.Add(Sub("Window", [
            Item("Minimize", () => WindowState = WindowState.Minimized),
            Item(WindowState == WindowState.Maximized ? "Restore" : "Maximize", () => OnMaximize(this, new RoutedEventArgs())),
            .. OpenTabItems()]));
        menu.Items.Add(Sub("Help", Entry(a.CheckForUpdates), Entry(a.ReleaseNotes), Entry(a.ReportProblem), null, Entry(a.About)));
        return menu;
    }

    /// <summary>The folding commands, in the Code menu and the editor's own.</summary>
    private MenuItem FoldingMenu()
    {
        Actions a = actions;
        return Sub("Folding",
            Entry(a.FoldAll), Entry(a.UnfoldAll),
            null,
            Entry(a.FoldRecursively), Entry(a.UnfoldRecursively),
            null,
            Entry(a.FoldLevel1), Entry(a.FoldLevel2), Entry(a.FoldLevel3), Entry(a.FoldLevel4), Entry(a.FoldLevel5),
            null,
            Entry(a.FoldToDefinitions), Entry(a.FoldDocComments));
    }

    private MenuItem RecentFoldersMenu()
    {
        MenuItem recent = Sub("Recent Folders", RecentFolders().Select(folder => Item(folder, () => ChooseWindow(folder))));
        recent.IsEnabled = recent.Items.Count > 0;
        return recent;
    }

    /// <summary>The open tabs, after a line, the one shown ticked.</summary>
    private IEnumerable<Control?> OpenTabItems() => tabBar.Count == 0 ? []
        : tabBar.All.Select(tab => (Control?)MenuChoice.Of(tab.Title, tab == tabBar.Selected, () => tabBar.Show(tab))).Prepend(null);

    /// <summary>The licences of what Nibbles is made with: the file a release carries beside the program, else its page.</summary>
    private void ShowLicences()
    {
        string carried = Path.Combine(AppContext.BaseDirectory, "THIRD_PARTY_NOTICES.md");
        if (File.Exists(carried))
        {
            OpenFile(carried);
        }
        else
        {
            OpenWeb(Product.Notices);
        }
    }

    private async void OpenWeb(Uri page)
    {
        if (!await Launcher.LaunchUriAsync(page))
        {
            StatusBar.Said = $"No browser was found. The page is {page}";
        }
    }

    /// <summary>Wraps long lines at the editor's edge, or lets them run on; every open file follows, and the choice is kept.</summary>
    private void ToggleWordWrap()
    {
        settings.Change(Declared.WordWrap, !settings.WordWrap);
        StatusBar.Said = settings.WordWrap ? "Word wrap on" : "Word wrap off";
    }

    private void SetTheme(string theme) => ChooseTheme(theme);

    /// <summary>Takes a theme the user chose: its colours and look, and the arrangement it opens the window in. Chosen again,
    /// it is taken up again.</summary>
    internal void ChooseTheme(string theme)
    {
        Declared.Theme.Set(settings, theme);
        settings.Announce(Declared.Theme);
    }

    private void SetAppearance(string appearance) => settings.Change(Declared.Appearance, appearance);

    private void SetFontSize(double size) => settings.Change(Declared.FontSize, size);

    private void NewWindow() => NewWindow(Folder);

    private void NewWindow(string folder)
    {
        try
        {
            ProcessStartInfo start = new(Environment.ProcessPath!) { UseShellExecute = false };
            start.ArgumentList.Add(folder);
            Process.Start(start)?.Dispose();
        }
        catch (Exception failed) when (failed is Win32Exception or InvalidOperationException)
        {
            StatusBar.Said = $"Could not open a window: {failed.Message}";
        }
    }
}
