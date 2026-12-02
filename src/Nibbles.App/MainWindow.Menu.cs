using System.ComponentModel;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Nibbles.Core;

namespace Nibbles.App;

/// <summary>The menu behind the title bar's button, laid out as Passenger's, and what only it reaches.</summary>
internal sealed partial class MainWindow
{
    private void StartMenu()
    {
        // Built before it is shown, so that it says what can be done now.
        MenuButton.Click += (_, _) => BuildMenu().ShowAt(MenuButton);
        SettingsButton.Click += (_, _) => ShowSettings();
    }

    private MenuFlyout BuildMenu()
    {
        EditorTab? editor = Active;
        bool file = editor is not null;
        bool source = editor is { Previewing: false };
        bool repository = git is not null;
        RoutedEventArgs none = new();

        MenuFlyout menu = new() { Placement = PlacementMode.BottomEdgeAlignedLeft };
        menu.Items.Add(Sub("File",
            Item("New File…", () => Create(folder: false)),
            Item("Open Folder…", () => OnOpenFolder(this, none), Shortcuts.OpenFolder),
            Item("Open File…", () => OnOpenFile(this, none), Shortcuts.OpenFile),
            Item("New Window", NewWindow, Shortcuts.NewWindow),
            null,
            Item("Save", () => editor?.Save(), Shortcuts.Save, file),
            Item("Save All", SaveAll, enabled: tabs.Count > 0),
            Item("Close Tab", () => Close(Tabs.SelectedItem as ITab), Shortcuts.CloseTab, tabs.Count > 0),
            Item("Close All Tabs", CloseAll, enabled: tabs.Any(tab => tab is not TerminalTab)),
            Item("Reopen Closed Tab", ReopenClosed, Shortcuts.ReopenTab, closed.Count > 0),
            null,
            Item("Settings…", ShowSettings, Shortcuts.Settings),
            Item("Exit", Close)));
        menu.Items.Add(Sub("Edit",
            Item("Undo", () => editor?.Editor.Undo(), Shortcuts.Undo, source && editor!.Editor.CanUndo),
            Item("Redo", () => editor?.Editor.Redo(), Shortcuts.Redo, source && editor!.Editor.CanRedo),
            null,
            Item("Cut", () => editor?.Editor.Cut(), Shortcuts.Cut, source),
            Item("Copy", () => editor?.Editor.Copy(), Shortcuts.Copy, source),
            Item("Paste", () => editor?.Editor.Paste(), Shortcuts.Paste, source),
            Item("Select All", () => editor?.Editor.SelectAll(), Shortcuts.SelectAll, source),
            null,
            Item("Find", () => editor?.Find(replace: false), Shortcuts.Find, source),
            Item("Replace", () => editor?.Find(replace: true), Shortcuts.Replace, source),
            Item("Find in Files", FindInFiles, Shortcuts.FindInFiles)));
        menu.Items.Add(Sub("View",
            Item("Explorer", () => ShowView(ExplorerStrip), Shortcuts.Explorer),
            Item("Search", () => ShowView(SearchStrip)),
            Item("Git", () => ShowView(GitStrip), Shortcuts.Git),
            Item("Connections", () => ShowView(ConnectionsStrip)),
            Item("Terminal", () => OnToggleTerminal(this, none), Shortcuts.Terminal),
            Item("Side Panel", () => ShowSidePanel(!SidePanel.IsVisible), Shortcuts.SidePanel),
            Item(settings.WordWrap ? "✓ Word Wrap" : "Word Wrap", ToggleWordWrap, Shortcuts.WordWrap),
            null,
            Item("Command Palette…", ShowCommands, Shortcuts.Commands),
            Item("Markdown Preview", TogglePreview, Shortcuts.Preview, editor?.IsMarkdown == true)));
        menu.Items.Add(Sub("Navigate",
            Item("Go to File…", GoToFile, Shortcuts.GoToFile),
            Item("Go to Line…", GoToLine, Shortcuts.GoToLine, file),
            null,
            Item("Next Tab", () => MoveTab(1), Shortcuts.NextTab, tabs.Count > 1),
            Item("Previous Tab", () => MoveTab(-1), Shortcuts.PreviousTab, tabs.Count > 1)));
        menu.Items.Add(Sub("Code",
            Item("Quick Information", () => editor?.Hover.ShowAtCaret(), Shortcuts.QuickInfo, source),
            Item("Trigger Completion", () => editor?.Complete(), Shortcuts.Complete, source && editor?.Language?.State == LspState.Ready),
            Item("Go to Definition", GoToDefinition, Shortcuts.GoToDefinition, source && editor?.Language?.State == LspState.Ready),
            Item("Rename Symbol…", RenameSymbol, Shortcuts.RenameSymbol, source && editor?.Language?.State == LspState.Ready),
            Item("Format Document", FormatDocument, Shortcuts.FormatDocument, source && (editor?.IsJson == true || editor?.Language?.State == LspState.Ready)),
            null,
            Item("Fold All", () => editor?.FoldAll(true), enabled: source),
            Item("Unfold All", () => editor?.FoldAll(false), enabled: source)));
        menu.Items.Add(Sub("Run",
            Item("Run Script or Selection", () => Run(editor!, editor!.Selection), enabled: file && Shells.ForScript(editor!.Path) is not null)));
        menu.Items.Add(Sub("Tools",
            Item("New PowerShell Terminal", () => NewTerminal(ShellType.PowerShell), Shortcuts.NewTerminal),
            Item("New Git Bash Terminal", () => NewTerminal(ShellType.GitBash)),
            null,
            Item("New Connection…", () => EditConnection(null))));
        GitStatus? status = gitStatus;
        menu.Items.Add(Sub("Git",
            Item("Commit…", () => ShowView(GitStrip), enabled: repository),
            Item("Fetch", () => RunGit(r => r.FetchAsync(), false), enabled: repository),
            Item("Pull", () => RunGit(r => r.PullAsync(), true), enabled: repository),
            Item("Push", () => RunGit(r => r.PushAsync(status!), false), enabled: status is not null),
            null,
            Item("Stash All Changes", () => RunGit(r => r.StashAsync(string.Empty), true), enabled: status is { } s && s.Staged.Count + s.Unstaged.Count > 0),
            Item("Pop Latest Stash", () => RunGit(r => r.PopAsync(gitStashes[0]), true), enabled: gitStashes.Count > 0),
            null,
            Item("Branches…", () => BranchButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)), enabled: repository)));
        menu.Items.Add(Sub("Window",
            Item("Minimize", () => WindowState = WindowState.Minimized),
            Item(WindowState == WindowState.Maximized ? "Restore" : "Maximize", () => OnMaximize(this, none))));
        menu.Items.Add(Sub("Help",
            Item("About Nibbles", async () => await Dialogs.TellAsync(this, "About Nibbles",
                $"Nibbles {SettingsWindow.Version}\nA lightweight IDE for scripts and text files.\nMIT licence."))));
        return menu;
    }

    /// <summary>Wraps long lines at the editor's edge, or lets them run on; every open file follows, and the choice is kept.</summary>
    private void ToggleWordWrap()
    {
        settings.WordWrap = !settings.WordWrap;
        settings.Save();
        foreach (EditorTab tab in tabs.OfType<EditorTab>())
        {
            tab.Editor.WordWrap = settings.WordWrap;
        }
        PathStatus.Text = settings.WordWrap ? "Word wrap on" : "Word wrap off";
    }

    private static MenuItem Sub(string header, params MenuItem?[] items)
    {
        MenuItem menu = new() { Header = header };
        foreach (MenuItem? item in items)
        {
            menu.Items.Add(item is null ? new Separator() : item);
        }
        return menu;
    }

    private static MenuItem Item(string header, Action pick, string? keys = null, bool enabled = true)
    {
        // The keys are shown only: the window hears them itself.
        DockPanel row = new() { MinWidth = Sizes.MenuItem };
        if (keys is not null)
        {
            TextBlock shown = new() { Text = keys, Opacity = Fades.Dim, FontSize = TextSizes.Caption, Margin = new Avalonia.Thickness(Gaps.Page, 0, 0, 0) };
            DockPanel.SetDock(shown, Dock.Right);
            row.Children.Add(shown);
        }
        row.Children.Add(new TextBlock { Text = header });
        MenuItem item = new() { Header = row, IsEnabled = enabled };
        Avalonia.Automation.AutomationProperties.SetName(item, header);
        item.Click += (_, _) => pick();
        return item;
    }

    private void ShowSettings() => _ = new SettingsWindow(settings, SetTheme, SetAppearance, SetFontSize).ShowDialog(this);

    private void SetTheme(string theme)
    {
        settings.Theme = theme;
        settings.ApplyTheme(Avalonia.Application.Current!);
        settings.Save();
    }

    private void SetAppearance(string appearance)
    {
        settings.Appearance = appearance;
        settings.ApplyTheme(Avalonia.Application.Current!);
        settings.Save();
    }

    private void SetFontSize(double size)
    {
        settings.FontSize = size;
        foreach (EditorTab tab in tabs.OfType<EditorTab>())
        {
            tab.Editor.FontSize = size;
        }
        foreach (DiffTab diff in tabs.OfType<DiffTab>())
        {
            diff.FontSize = size;
        }
        Terminals.TerminalFontSize = size;
        foreach (TerminalTab terminal in tabs.OfType<TerminalTab>())
        {
            terminal.Handle.View.FontSize = size;
        }
        settings.Save();
    }

    private async void RunGit(Func<Git, Task> operation, bool changesFiles) => Report(await OperateAsync(operation, changesFiles));

    private void NewWindow()
    {
        try
        {
            ProcessStartInfo start = new(Environment.ProcessPath!) { UseShellExecute = false };
            start.ArgumentList.Add(root.Path);
            Process.Start(start)?.Dispose();
        }
        catch (Exception failed) when (failed is Win32Exception or InvalidOperationException)
        {
            PathStatus.Text = $"Could not open a window: {failed.Message}";
        }
    }

    private void CloseAll()
    {
        // Files and diffs; a terminal in the tab bar has a login running, which one command should not end.
        foreach (ITab tab in tabs.Where(tab => tab is not TerminalTab).ToList())
        {
            Close(tab);
        }
    }

    private void MoveTab(int by)
    {
        if (tabs.Count > 0)
        {
            Tabs.SelectedIndex = (Tabs.SelectedIndex + by + tabs.Count) % tabs.Count;
        }
    }

    private async void GoToLine()
    {
        if (Active is not { } tab)
        {
            return;
        }
        string? typed = await Dialogs.AskAsync(this, $"Go to line (1–{tab.Editor.Document.LineCount})", string.Empty);
        if (int.TryParse(typed, out int line))
        {
            tab.Go(line, 1, 0);
        }
        tab.Focus();
    }
}
