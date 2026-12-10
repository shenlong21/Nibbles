using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Nibbles.App.Docking;
using Nibbles.App.Terminals;
using Nibbles.Editor.LanguageServers;
using Passenger.Editor;
using Nibbles.Core.Scripts;

namespace Nibbles.App.Shell;

/// <summary>The window's commands, each declared once (<see cref="AppAction"/>): the menu, the command palette, the keys the
/// window hears and the tips all read them from here.</summary>
internal sealed partial class MainWindow
{
    private Actions actions = null!;

    private void StartActions() => actions = new Actions(this);

    /// <summary>Runs the command whose keys a press is, where the window hears them: as before the registry, a command's keys
    /// run it whether or not the menu would grey it (it does nothing where there is nothing to do). A press a terminal has
    /// runs only a command that goes over the shell (<see cref="AppAction.OverShell"/>); the rest are the shell's.</summary>
    private bool HearAction(KeyEventArgs e, bool inShell)
    {
        foreach (AppAction action in actions.All)
        {
            if ((!inShell || action.OverShell) && action.Matches(e))
            {
                e.Handled = true;
                action.Run();
                return true;
            }
        }
        return false;
    }

    /// <summary>A command's item in the menu: its keys at its end, greyed while it cannot run, ticked while it is on.</summary>
    private static MenuItem Entry(AppAction action) => action.On is { } on
        ? ListMenus.Toggle(action.Name, on(), action.Run, action.Keys)
        : ListMenus.Item(action.Name, action.Run, action.Keys, action.Can());

    /// <summary>Every command, in the order the palette lists them: those of the file shown first.</summary>
    private sealed class Actions(MainWindow w)
    {
        private static readonly RoutedEventArgs None = new();

        private bool File => w.Active is not null;

        private bool Source => w.Active is { Previewing: false };

        private bool Ready => Source && w.Active?.Language?.State == LspState.Ready;

        private bool Repository => w.scm.Repository is not null;

        // The file shown.
        public AppAction RunScript { get; } = new("Run Script or Selection", Shortcuts.RunScript, () => w.terminal.Run(w.Active!, w.Active!.Selection))
        {
            Can = () => w.Active is { } tab && Shells.ForScript(tab.Path) is not null,
        };

        public AppAction MarkdownPreview { get; } = new("Markdown Preview", Shortcuts.Preview, w.TogglePreview)
        {
            Can = () => w.Active?.IsMarkdown == true,
            Palette = "Markdown: Toggle Preview",
        };

        public AppAction FormatJson { get; } = new("JSON: Format Document", Shortcuts.FormatDocument, () => w.Active?.FormatJson())
        {
            Can = () => w.Active is { IsJson: true },
            Heard = false,
        };

        public AppAction GoToSymbol { get; } = new("Go to Symbol in File", Shortcuts.GoToSymbol, w.languageServers.GoToSymbol)
        {
            Can = () => w.actions.File,
        };

        public AppAction FindUsages { get; } = new("Find Usages", Shortcuts.FindUsages, w.languageServers.FindUsages)
        {
            Can = () => w.actions.File,
        };

        public AppAction Back { get; } = new("Back", Shortcuts.Back, () => w.navigation.Back())
        {
            Can = () => w.navigation.CanGoBack,
            Why = "nowhere to go back to",
        };

        public AppAction Forward { get; } = new("Forward", Shortcuts.Forward, () => w.navigation.Forward())
        {
            Can = () => w.navigation.CanGoForward,
            Why = "nowhere to go forward to",
        };

        public AppAction GoToDefinition { get; } = new("Go to Definition", Shortcuts.GoToDefinition, w.languageServers.GoToDefinition)
        {
            Can = () => w.actions.Ready,
            Heard = false,
        };

        public AppAction RenameSymbol { get; } = new("Rename Symbol…", Shortcuts.RenameSymbol, w.languageServers.RenameSymbol)
        {
            Can = () => w.actions.Ready,
            Heard = false,
        };

        public AppAction FormatDocument { get; } = new("Format Document", Shortcuts.FormatDocument, w.languageServers.FormatDocument)
        {
            Can = () => w.actions.Source && (w.Active?.IsJson == true || w.actions.Ready),
        };

        // The editor's own commands on lines and carets.
        public AppAction MoveLineUp { get; } = Editing(w, "Move Line Up", Shortcuts.MoveLineUp, EditorActions.MoveLineUp);

        public AppAction MoveLineDown { get; } = Editing(w, "Move Line Down", Shortcuts.MoveLineDown, EditorActions.MoveLineDown);

        public AppAction DuplicateLine { get; } = Editing(w, "Duplicate Line", Shortcuts.DuplicateLine, EditorActions.Duplicate);

        public AppAction DeleteLine { get; } = Editing(w, "Delete Line", Shortcuts.DeleteLine, EditorActions.DeleteLine);

        public AppAction JoinLines { get; } = Editing(w, "Join Lines", Shortcuts.JoinLines, EditorActions.JoinLines);

        public AppAction ToggleCase { get; } = Editing(w, "Toggle Upper and Lower Case", null, EditorActions.ToggleCase);

        public AppAction LineComment { get; } = Editing(w, "Toggle Line Comment", Shortcuts.LineComment, EditorActions.ToggleLineComment);

        public AppAction BlockComment { get; } = Editing(w, "Toggle Block Comment", Shortcuts.BlockComment, EditorActions.ToggleBlockComment);

        public AppAction NextOccurrence { get; } = Editing(w, "Add Next Occurrence", Shortcuts.NextOccurrence, EditorActions.SelectNextOccurrence, changes: false);

        public AppAction AllOccurrences { get; } = Editing(w, "Select All Occurrences", Shortcuts.AllOccurrences, EditorActions.SelectAllOccurrences, changes: false);

        public AppAction CaretAbove { get; } = Editing(w, "Add Caret Above", Shortcuts.CaretAbove, EditorActions.CloneCaretAbove, changes: false);

        public AppAction CaretBelow { get; } = Editing(w, "Add Caret Below", Shortcuts.CaretBelow, EditorActions.CloneCaretBelow, changes: false);

        public AppAction ColumnMode { get; } = new("Column Selection Mode", Shortcuts.ColumnMode, () => w.Active?.Editor.TryExecute(EditorActions.ToggleColumnMode))
        {
            Can = () => w.actions.Source,
            Heard = false,
            On = () => w.Active?.Editor.ColumnMode == true,
        };

        public AppAction MatchBracket { get; } = Editing(w, "Go to Matching Bracket", Shortcuts.MatchBracket, EditorActions.MatchBrace, changes: false);

        // How the text is shown.
        public AppAction ZoomIn { get; } = new("Zoom In", Shortcuts.ZoomIn, () => w.Zoom(1)) { AlsoKeys = "Ctrl+Add" };

        public AppAction ZoomOut { get; } = new("Zoom Out", Shortcuts.ZoomOut, () => w.Zoom(-1)) { AlsoKeys = "Ctrl+Subtract" };

        public AppAction ZoomReset { get; } = new("Reset Zoom", Shortcuts.ZoomReset, () => w.Zoom(0)) { AlsoKeys = "Ctrl+NumPad0" };

        public AppAction Whitespace { get; } = new("Show Whitespace", null, () => w.modes.ToggleWhitespace()) { On = () => w.settings.ShowWhitespace };

        public AppAction VimKeys { get; } = new("Vim Keys", null, () => w.modes.ToggleVim()) { On = () => w.settings.VimKeys };

        // Files and the window.
        public AppAction GoToFile { get; } = new("Go to File…", Shortcuts.GoToFile, w.GoToFile) { OverShell = true };

        public AppAction FindInFiles { get; } = new("Find in Files", Shortcuts.FindInFiles, () => w.FindInFiles(replace: false)) { OverShell = true };

        public AppAction ReplaceInFiles { get; } = new("Replace in Files", Shortcuts.ReplaceInFiles, () => w.FindInFiles(replace: true)) { OverShell = true };

        public AppAction OpenFolder { get; } = new("Open Folder…", Shortcuts.OpenFolder, () => w.OnOpenFolder(w, None));

        public AppAction Clone { get; } = new("Clone Repository…", null, () => w.scm.Clone());

        public AppAction OpenFile { get; } = new("Open File…", Shortcuts.OpenFile, () => w.OnOpenFile(w, None));

        public AppAction NewUntitled { get; } = new("New Untitled File", Shortcuts.NewUntitled, () => w.tabBar.OpenUntitled());

        public AppAction NewFile { get; } = new("New File…", null, () => w.explorer.Create(folder: false));

        public AppAction Save { get; } = new("Save", Shortcuts.Save, w.SaveActive) { Can = () => w.actions.File };

        public AppAction SaveAll { get; } = new("Save All", null, () => w.tabBar.SaveAll()) { Can = () => w.tabBar.Count > 0 };

        public AppAction CloseTab { get; } = new("Close Tab", Shortcuts.CloseTab, () => w.tabBar.Close(w.tabBar.Selected)) { Can = () => w.tabBar.Count > 0 };

        public AppAction CloseAll { get; } = new("Close All Tabs", null, () => w.tabBar.CloseAll())
        {
            Can = () => w.tabBar.All.Any(tab => tab is not TerminalTab),
        };

        public AppAction ReopenClosed { get; } = new("Reopen Closed Tab", Shortcuts.ReopenTab, () => w.tabBar.ReopenClosed())
        {
            Can = () => w.tabBar.CanReopen,
            OverShell = true,
        };

        public AppAction CloseOthers { get; } = new("Close Other Tabs", null, () => w.tabBar.CloseOthers(w.tabBar.Selected!))
        {
            Can = () => w.tabBar.Selected is { } tab && w.tabBar.All.Any(other => other != tab && other is not TerminalTab),
        };

        public AppAction CloseToRight { get; } = new("Close Tabs to the Right", null, () => w.tabBar.CloseOthers(w.tabBar.Selected!, onlyAfter: true))
        {
            Can = () => w.tabBar.Selected is { } tab && w.tabBar.All.SkipWhile(other => other != tab).Skip(1).Any(other => other is not TerminalTab),
        };

        public AppAction CopyPath { get; } = new("Copy Path", null, () => w.CopyText(w.ShownPath!)) { Can = () => w.ShownPath is not null };

        public AppAction ShowInFileManager { get; } = new(Nibbles.Core.Files.FileManager.Words, null, () => w.ShowInFileManager(w.ShownPath!))
        {
            Can = () => w.ShownPath is not null,
        };

        public AppAction TerminalHere { get; } = new("Open Terminal Here", null, () => w.TerminalHere(w.ShownPath!))
        {
            Can = () => w.ShownPath is not null,
        };

        public AppAction SidePanel { get; } = new("Side Panel", Shortcuts.SidePanel, () => w.tools.ShowSide(!w.tools.SideShown))
        {
            Palette = "Toggle Side Panel",
            OverShell = true,
        };

        public AppAction MaximisePanel { get; } = new("Maximize Tool Window", null, () =>
        {
            if (w.tools.MaximiseTarget is { } window)
            {
                w.tools.ToggleMaximised(window);
            }
        })
        {
            Can = () => w.tools.MaximiseTarget is not null,
            On = () => w.tools.Maximised,
        };

        public AppAction ResetLayout { get; } = new(DockingWords.ResetLayout, null, () => w.ResetLayout()) { Palette = DockingWords.ResetLayout };

        public AppAction HideAllPanels { get; } = new("Hide or Restore All Panels", null, () => w.tools.ToggleAll());

        public AppAction ReleaseNotes { get; } = new("Release Notes", null, () => w.OpenWeb(Product.Releases));

        public AppAction CheckForUpdates { get; } = new("Check for Updates", null, () => w.updates.CheckNow());

        public AppAction ReportProblem { get; } = new("Report a Problem…", null, () => w.OpenWeb(Product.Issues));

        public AppAction Terminal { get; } = new("Terminal", Shortcuts.Terminal, () => w.tools.Toggle(ToolWindowIds.Terminal))
        {
            Palette = "Toggle Terminal",
            Heard = false,
        };

        public AppAction Problems { get; } = new("Problems", Shortcuts.Problems, () => w.tools.Toggle(ToolWindowIds.Problems))
        {
            Palette = "Toggle Problems",
            OverShell = true,
        };

        public AppAction NewTerminal { get; } = new("New Terminal", Shortcuts.NewTerminal, () => w.terminal.NewChosen())
        {
            Heard = false,
        };

        public AppAction NewPowerShell { get; } = new("New PowerShell Terminal", null, () => w.terminal.New(ShellType.PowerShell));

        public AppAction NewGitBash { get; } = new("New Git Bash Terminal", null, () => w.terminal.New(ShellType.GitBash));

        public AppAction Explorer { get; } = Showing(w, ToolWindowIds.Explorer);

        public AppAction Git { get; } = Showing(w, ToolWindowIds.Git);

        public AppAction Connections { get; } = Showing(w, ToolWindowIds.Connections);
        public AppAction Structure { get; } = Showing(w, ToolWindowIds.Structure);
        public AppAction LocalHistory { get; } = new("Local History", null, () =>
        {
            w.tools.Show(ToolWindowIds.History);
            w.history.ShowVersions();
        })
        { Palette = "Show Local History", OverShell = true };

        public AppAction FileHistory { get; } = new("File History", null, () =>
        {
            w.tools.Show(ToolWindowIds.History);
            w.history.ShowCommits();
        })
        { Can = () => w.actions.Repository, Palette = "Git: File History" };
        public AppAction FindWindow { get; } = Showing(w, ToolWindowIds.Find);

        public AppAction Settings { get; } = new("Settings…", Shortcuts.Settings, () => w.ShowSettings()) { OverShell = true };

        public AppAction GoToLine { get; } = new("Go to Line…", Shortcuts.GoToLine, w.GoToLine) { Can = () => w.actions.File };

        public AppAction NewWindow { get; } = new("New Window", Shortcuts.NewWindow, w.NewWindow) { OverShell = true };

        public AppAction Exit { get; } = new("Exit", null, w.Close);

        // Git.
        public AppAction Commit { get; } = new("Commit…", null, () => w.tools.Show(ToolWindowIds.Git)) { Can = () => w.actions.Repository, Palette = "Git: Commit…" };

        public AppAction Fetch { get; } = new("Fetch", null, () => w.scm.Run(r => r.FetchAsync(), false)) { Can = () => w.actions.Repository, Palette = "Git: Fetch" };

        public AppAction Pull { get; } = new("Pull", null, () => w.scm.Run(r => r.PullAsync(), true)) { Can = () => w.actions.Repository, Palette = "Git: Pull" };

        public AppAction Push { get; } = new("Push", null, () => w.scm.Run(r => r.PushAsync(w.scm.Status!), false))
        {
            Can = () => w.scm.Status is not null,
            Palette = "Git: Push",
        };

        public AppAction StashAll { get; } = new("Stash All Changes", null, () => w.scm.Run(r => r.StashAsync(string.Empty), true))
        {
            Can = () => w.scm.Status is { } s && s.Staged.Count + s.Unstaged.Count > 0,
            Palette = "Git: Stash All Changes",
        };

        public AppAction PopStash { get; } = new("Pop Latest Stash", null, () => w.scm.Run(r => r.PopAsync(w.scm.Stashes[0]), true))
        {
            Can = () => w.scm.Stashes.Count > 0,
            Palette = "Git: Pop Latest Stash",
        };

        public AppAction DiscardChange { get; } = new("Discard Change at Caret", Shortcuts.DiscardChange, () => w.scm.DiscardAtCaret())
        {
            Can = () => w.actions.Repository && (w.actions.Source || w.tabBar.Selected is SourceControl.DiffTab { CanEdit: true }),
            Palette = "Git: Discard Change at Caret",
        };

        public AppAction NewBranch { get; } = new("New Branch…", null, () => w.scm.NewBranch()) { Can = () => w.actions.Repository, Palette = "Git: New Branch…" };

        public AppAction Branches { get; } = new("Branches…", null, () => w.scm.ShowBranches()) { Palette = "Git: Branches…" };

        // Editing, the editor's own keys.
        public AppAction Undo { get; } = new("Undo", Shortcuts.Undo, () => w.Active?.Editor.TryExecute(EditorActions.Undo))
        {
            Can = () => w.actions.Source && w.Active!.Editor.Document.CanUndo,
            Heard = false,
        };

        public AppAction Redo { get; } = new("Redo", Shortcuts.Redo, () => w.Active?.Editor.TryExecute(EditorActions.Redo))
        {
            Can = () => w.actions.Source && w.Active!.Editor.Document.CanRedo,
            Heard = false,
        };

        public AppAction Cut { get; } = new("Cut", Shortcuts.Cut, () => w.Active?.Editor.TryExecute(EditorActions.Cut)) { Can = () => w.actions.Source, Heard = false };

        public AppAction Copy { get; } = new("Copy", Shortcuts.Copy, () => w.Active?.Editor.TryExecute(EditorActions.Copy)) { Can = () => w.actions.Source, Heard = false };

        public AppAction Paste { get; } = new("Paste", Shortcuts.Paste, () => w.Active?.Editor.TryExecute(EditorActions.Paste)) { Can = () => w.actions.Source, Heard = false };

        public AppAction SelectAll { get; } = new("Select All", Shortcuts.SelectAll, () => w.Active?.Editor.TryExecute(EditorActions.SelectAll)) { Can = () => w.actions.Source, Heard = false };

        public AppAction Find { get; } = new("Find", Shortcuts.Find, () => w.Active?.Find(replace: false, Nibbles.App.FindInFiles.FindInFilesPopup.Options)) { Can = () => w.actions.Source };

        public AppAction Replace { get; } = new("Replace", Shortcuts.Replace, () => w.Active?.Find(replace: true, Nibbles.App.FindInFiles.FindInFilesPopup.Options)) { Can = () => w.actions.Source };

        public AppAction WordWrap { get; } = new("Word Wrap", Shortcuts.WordWrap, w.ToggleWordWrap) { On = () => w.settings.WordWrap };

        public AppAction CommandPalette { get; } = new("Command Palette…", Shortcuts.Commands, w.ShowCommands) { OverShell = true };

        public AppAction SwitchTab { get; } = new("Switch Tab", Shortcuts.SwitchTab, () => w.SwitchTab(1)) { Can = () => w.tabBar.Count > 1, OverShell = true };

        public AppAction SwitchTabBack { get; } = new("Switch Tab, Backwards", Shortcuts.SwitchTabBack, () => w.SwitchTab(-1))
        {
            Can = () => w.tabBar.Count > 1,
            OverShell = true,
        };

        public AppAction PinTab { get; } = new("Pin Tab", null, () => w.tabBar.TogglePin(w.tabBar.Selected!))
        {
            Can = () => w.tabBar.Selected is Nibbles.Editor.EditorTab,
            On = () => w.tabBar.Selected?.Pinned == true,
        };

        public AppAction NextProblem { get; } = new("Next Problem", Shortcuts.NextProblem, () => w.problems.Step(1)) { Can = () => w.actions.File };

        public AppAction PreviousProblem { get; } = new("Previous Problem", Shortcuts.PreviousProblem, () => w.problems.Step(-1)) { Can = () => w.actions.File };

        public AppAction NextTab { get; } = new("Next Tab", Shortcuts.NextTab, () => w.tabBar.Move(1)) { Can = () => w.tabBar.Count > 1, OverShell = true };

        public AppAction PreviousTab { get; } = new("Previous Tab", Shortcuts.PreviousTab, () => w.tabBar.Move(-1)) { Can = () => w.tabBar.Count > 1, OverShell = true };

        public AppAction QuickInfo { get; } = new("Quick Information", Shortcuts.QuickInfo, () => w.Active?.Hover.ShowAtCaret()) { Can = () => w.actions.Source };

        public AppAction Complete { get; } = new("Trigger Completion", Shortcuts.Complete, () => w.Active?.Complete()) { Can = () => w.actions.Ready, Heard = false };

        public AppAction FoldAll { get; } = new("Fold All", null, () => w.Active?.FoldAll(true)) { Can = () => w.actions.Source };

        public AppAction UnfoldAll { get; } = new("Unfold All", null, () => w.Active?.FoldAll(false)) { Can = () => w.actions.Source };

        public AppAction NewConnection { get; } = new("New Connection…", null, () => w.connections.Edit(null));

        public AppAction About { get; } = new("About Nibbles", null, () => _ = new About.AboutWindow(w.ShowLicences).ShowDialog(w));

        /// <summary>A command the editor does itself and hears the keys of; one that changes the text cannot run on text
        /// that is only read.</summary>
        private static AppAction Editing(MainWindow w, string name, string? keys, string action, bool changes = true) =>
            new(name, keys, () => w.Active?.Editor.TryExecute(action))
            {
                Can = () => w.actions.Source && (!changes || !w.Active!.Editor.IsReadOnly),
                Heard = false,
            };

        /// <summary>The command that brings a tool window into view: named and keyed as the window is.</summary>
        private static AppAction Showing(MainWindow w, string id)
        {
            ToolWindow window = w.tools[id];
            return new AppAction(window.Title, window.Keys, () => w.tools.Show(id)) { Palette = $"Show {window.Title}", OverShell = true };
        }

        /// <summary>Every command, the palette's order.</summary>
        public IReadOnlyList<AppAction> All => all ??=
        [
            RunScript, MarkdownPreview, FormatJson, Back, Forward, GoToSymbol, FindUsages, GoToDefinition, RenameSymbol, FormatDocument,
            GoToFile, FindInFiles, ReplaceInFiles, OpenFolder, Clone, OpenFile, NewUntitled, NewFile, Save, SaveAll, CloseTab, CloseAll, CloseOthers, CloseToRight, ReopenClosed,
            CopyPath, ShowInFileManager, TerminalHere,
            SidePanel, MaximisePanel, HideAllPanels, ResetLayout, Terminal, Problems, NewTerminal, NewPowerShell, NewGitBash, Explorer, Git, Connections, Structure, LocalHistory, FindWindow, Settings, GoToLine, NewWindow,
            Commit, Fetch, Pull, Push, StashAll, PopStash, DiscardChange, FileHistory, NewBranch, Branches,
            Undo, Redo, Cut, Copy, Paste, SelectAll, Find, Replace, WordWrap, CommandPalette, NextTab, PreviousTab,
            QuickInfo, Complete, FoldAll, UnfoldAll, NewConnection,
            MoveLineUp, MoveLineDown, DuplicateLine, DeleteLine, JoinLines, ToggleCase, LineComment, BlockComment,
            NextOccurrence, AllOccurrences, CaretAbove, CaretBelow, ColumnMode, MatchBracket,
            ZoomIn, ZoomOut, ZoomReset, Whitespace, VimKeys, SwitchTab, SwitchTabBack, PinTab, NextProblem, PreviousProblem, CheckForUpdates, ReleaseNotes, ReportProblem, About, Exit,
        ];

        private IReadOnlyList<AppAction>? all;
    }
}
