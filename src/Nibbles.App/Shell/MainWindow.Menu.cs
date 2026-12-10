using System.ComponentModel;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Nibbles.Editor;

using Nibbles.App.SourceControl;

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

    private MenuFlyout BuildMenu()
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
            Entry(a.Cut), Entry(a.Copy), Entry(a.Paste), Entry(a.SelectAll),
            null,
            Entry(a.Find), Entry(a.Replace), Entry(a.FindInFiles), Entry(a.ReplaceInFiles),
            null,
            Sub("Lines",
                Entry(a.MoveLineUp), Entry(a.MoveLineDown), Entry(a.DuplicateLine), Entry(a.DeleteLine), Entry(a.JoinLines),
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
            Entry(a.Back), Entry(a.Forward), null,
            Entry(a.GoToSymbol), Entry(a.FindUsages),
            Entry(a.GoToFile), Entry(a.GoToLine), Entry(a.MatchBracket),
            null,
            Entry(a.NextProblem), Entry(a.PreviousProblem),
            null,
            Entry(a.SwitchTab), Entry(a.NextTab), Entry(a.PreviousTab)));
        menu.Items.Add(Sub("Code",
            Entry(a.QuickInfo), Entry(a.Complete), Entry(a.GoToDefinition), Entry(a.RenameSymbol), Entry(a.FormatDocument),
            null,
            Entry(a.FoldAll), Entry(a.UnfoldAll),
            null,
            Entry(a.LineComment), Entry(a.BlockComment)));
        menu.Items.Add(Sub("Run", Entry(a.RunScript)));
        menu.Items.Add(Sub("Tools",
            Entry(a.NewPowerShell), Entry(a.NewGitBash),
            null,
            Entry(a.NewConnection)));
        menu.Items.Add(Sub("Git",
            Entry(a.Commit), Entry(a.Fetch), Entry(a.Pull), Entry(a.Push),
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
        settings.WordWrap = !settings.WordWrap;
        settings.Save();
        foreach (EditorTab tab in tabBar.All.OfType<EditorTab>())
        {
            tab.Editor.SoftWrap = settings.WordWrap;
        }
        StatusBar.Said = settings.WordWrap ? "Word wrap on" : "Word wrap off";
    }

    private void ShowSettings() => _ = new SettingsWindow(settings, SetTheme, SetAppearance, SetFontSize, SetArrangement, modes.ToggleWhitespace, modes.ToggleVim, updates.SettingChanged).ShowDialog(this);

    private void SetTheme(string theme) => ChooseTheme(theme);

    /// <summary>Takes a theme the user chose: its colours and look, and the arrangement it opens the window in.</summary>
    internal void ChooseTheme(string theme)
    {
        settings.Theme = theme;
        settings.ApplyTheme(Avalonia.Application.Current!);
        // High Contrast may be standing in for the one chosen, whose arrangement then waits.
        if (Themes.Current.Name == Themes.Find(theme).Name)
        {
            OpenAsThemeSays();
        }
        settings.Save();
    }

    private void SetAppearance(string appearance)
    {
        settings.Appearance = appearance;
        settings.ApplyTheme(Avalonia.Application.Current!);
        settings.Save();
    }

    private void SetArrangement()
    {
        FollowTheme();
        settings.Save();
    }

    private void SetFontSize(double size)
    {
        settings.FontSize = size;
        settings.FontSizeChosen = true;
        ApplyFontSize();
        settings.Save();
    }

    /// <summary>Gives every open view of code the size that holds now: another theme may bring its own.</summary>
    private void ApplyFontSize()
    {
        double size = settings.EditorSize;
        foreach (EditorTab tab in tabBar.All.OfType<EditorTab>())
        {
            tab.Editor.FontSize = size;
        }
        foreach (DiffTab diff in tabBar.All.OfType<DiffTab>())
        {
            diff.FontSize = size;
        }
        terminal.FontSize = size;
    }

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

    private async void GoToLine()
    {
        if (Active is not { } tab)
        {
            return;
        }
        string? typed = await Dialogs.AskAsync(this, $"Go to line[:column] (1–{tab.Editor.Document.Snapshot.LineCount})", string.Empty);
        if (Nibbles.Core.Text.LinePlace.Of(typed) is var (line, column))
        {
            navigation.Jump(() => tab.Go(line, column, 0));
        }
        tab.Focus();
    }
}
