using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Nibbles.App.Bookmarks;
using Nibbles.App.FolderTrust;
using Nibbles.App.PasteHistory;
using Nibbles.App.RecentFiles;
using Nibbles.App.ScriptArguments;
using Nibbles.Core.Features;
using Nibbles.App.ServerFiles;
using Nibbles.App.ServerScripts;
using Nibbles.App.SourceControl;
using Nibbles.App.Docking;
using Nibbles.App.Terminals;
using Nibbles.Editor.LanguageServers;
using Passenger.Core;
using Passenger.Editor;
using Nibbles.Core.Scripts;

namespace Nibbles.App.Shell;

/// <summary>The window's commands, each declared once (<see cref="AppAction"/>): the menu, the command palette, the keys the
/// window hears and the tips all read them from here.</summary>
internal sealed partial class MainWindow
{
    private Actions actions = null!;

    private void StartActions() => actions = new Actions(this);

    /// <summary>Every command of the window, as the palette lists them.</summary>
    internal IReadOnlyList<AppAction> Commands => actions.All;

    /// <summary>Runs the command whose keys a press is, where the window hears them: as before the registry, a command's keys
    /// run it whether or not the menu would grey it (it does nothing where there is nothing to do). A press a terminal has
    /// runs only a command that goes over the shell (<see cref="AppAction.OverShell"/>); the rest are the shell's.</summary>
    private bool HearAction(KeyEventArgs e, bool inShell)
    {
        // Commands may share a key only where each says so (SharesKeys; F5: Run Script, Refresh Folder): the first of those
        // that can run now takes it, else the first. A command that does not say so has its key to itself, whatever else matches.
        List<AppAction> matched = [.. actions.All.Where(action => (!inShell || action.OverShell) && action.Matches(e))];
        AppAction? pressed = matched.FirstOrDefault();
        if (pressed is { SharesKeys: true })
        {
            pressed = matched.Where(action => action.SharesKeys).FirstOrDefault(action => action.Can()) ?? pressed;
        }
        if (pressed is not null)
        {
            e.Handled = true;
            RunByKeys(pressed);
            return true;
        }
        List<AppAction> begun = [.. actions.All.Where(action => (!inShell || action.OverShell) && action.Starts(e))];
        if (begun.Count == 0)
        {
            return false;
        }
        e.Handled = true;
        waiting = begun;
        waitingSaid = StatusBar.Said;
        StatusBar.Said = ShellWords.WaitingForSecondKey(begun[0].Keys!.Split(' ')[0]);
        return true;
    }

    /// <summary>The commands whose first of two keys was pressed, while the window waits for the second; null while it does not.</summary>
    private List<AppAction>? waiting;

    private string? waitingSaid;

    /// <summary>Hears the press that follows the first of a two-key command, before the editor does: the command whose second
    /// key it is runs; Escape, or any other key, ends the wait (a press of a modifier alone is part of the keys, and waits on).</summary>
    private bool HearSecondKey(KeyEventArgs e)
    {
        if (waiting is not { } started)
        {
            return false;
        }
        if (e.Key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin or Key.None)
        {
            return true;
        }
        waiting = null;
        StatusBar.Said = waitingSaid;
        e.Handled = true;
        if (started.FirstOrDefault(action => action.Follows(e)) is { } follows)
        {
            RunByKeys(follows);
        }
        return true;
    }

    /// <summary>Runs a command its keys were pressed for. Its keys run it whether or not the menu would grey it, except one that
    /// says why it cannot (<see cref="AppAction.Why"/>): where it cannot run, the status bar says why.</summary>
    private void RunByKeys(AppAction action)
    {
        if (action.Why is not null && !action.Can())
        {
            StatusBar.Said = ShellWords.CannotRun(action.Name, action.Why);
            return;
        }
        action.Run();
    }

    /// <summary>A command's item in the menu: its keys at its end, greyed while it cannot run, ticked while it is on, and not
    /// there while its feature is off.</summary>
    internal static MenuItem Entry(AppAction action)
    {
        MenuItem item = action.On is { } on
            ? ListMenus.Toggle(action.Name, on(), action.Run, action.Keys)
            : ListMenus.Item(action.Name, action.Run, action.Keys, action.Can(), action.Why);
        item.IsVisible = action.Offered;
        return item;
    }

    /// <summary>Every command, in the order the palette lists them: those of the file shown first.</summary>
    private sealed class Actions(MainWindow w)
    {
        private static readonly RoutedEventArgs None = new();

        private bool File => w.Active is not null;

        private bool Source => w.Active is { Previewing: false };

        private bool Ready => Source && w.Active?.Language?.State == LspState.Ready;

        private bool Repository => w.scm.Repository is not null;

        /// <summary>What a command that works on the open folder needs (<see cref="AppAction.Needs"/>).</summary>
        private static Func<string?> AFolder(MainWindow w) => () => w.Folder is null ? NoFolderWords.Why : null;

        /// <summary>What a command of the repository needs: a folder, and no repository in it that waits for trust.</summary>
        private static Func<string?> ATrustedFolder(MainWindow w) => () => w.Folder is null ? NoFolderWords.Why
            : w.scm.Waiting is not null ? FolderTrustWords.GitWhy : null;

        // The file shown.
        public AppAction RunScript { get; } = new("Run Script or Selection", Shortcuts.RunScript, () => w.RunTab(w.Active!, w.Active!.Selection))
        {
            // A file on a server runs there, if it is a script that runs on a server (Languages says); Shells is asked of a local one.
            Can = () => w.Active is { } tab && (tab.IsRemote ? w.scripts.IsScript(tab) : Shells.ForScript(tab.Path) is not null),
            Named = () => w.Active is { IsRemote: true } ? ServerScriptsWords.RunScript : null,
            SharesKeys = true,
        };

        // The path bar's button for a script: its arguments are set there, not asked at each run.
        public AppAction SetScriptArguments { get; } = new(ScriptArgumentsWords.SetArguments, null, () => UnawaitedWork.Observe(w.scriptArguments.SetAsync(w.Active!)))
        {
            Feature = AppFeatures.ScriptArguments,
            Can = () => w.scriptArguments.TargetOf(w.Active) is not null,
            Why = ScriptArgumentsWords.Why,
            Palette = ScriptArgumentsWords.PaletteAction,
            PaletteOnly = true,
        };

        // The server's page: its folders. The page has its own buttons and keys, so none is in a menu; the palette lists those
        // that can run. F5 is Run Script's key too, and goes to the one that can run now.
        public AppAction RefreshFolder { get; } = new(ServerFilesWords.RefreshFolder, Shortcuts.RefreshFolder, () => w.server.RefreshFront())
        {
            Can = () => w.server.CanRefresh,
            Why = ServerFilesWords.RefreshWhy,
            PaletteOnly = true,
            SharesKeys = true,
        };

        public AppAction FolderUp { get; } = new(ServerFilesWords.FolderUp, Shortcuts.FolderUp, () => w.server.UpFront())
        {
            Can = () => w.server.CanRefresh,
            Heard = false,
            PaletteOnly = true,
        };

        public AppAction TypePath { get; } = new(ServerFilesWords.TypePath, Shortcuts.TypePath, () => w.server.TypePathFront())
        {
            Can = () => w.server.CanRefresh,
            Heard = false,
            PaletteOnly = true,
        };

        public AppAction Reconnect { get; } = new(ServerFilesWords.Reconnect, null, () => w.server.ReconnectFront())
        {
            Can = () => w.server.CanReconnect,
            Why = ServerFilesWords.ReconnectWhy,
            PaletteOnly = true,
        };

        public AppAction StopServerTransfer { get; } = new(ServerFilesWords.StopTransfer, null, () => w.server.StopTransfer())
        {
            Can = () => w.server.CanStop,
            Why = ServerFilesWords.StopTransferWhy,
            PaletteOnly = true,
        };

        // A save the server refused for permission, asked again with sudo: the editor's banner has the button, the palette this.
        public AppAction SaveWithSudo { get; } = new(ServerFilesWords.SaveWithSudoAction, null, () => w.server.SaveWithSudoFront())
        {
            Can = () => w.server.CanSaveWithSudo,
            Why = ServerFilesWords.SaveWithSudoWhy,
            PaletteOnly = true,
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
            PaletteOnly = true,
        };

        public AppAction GoToSymbol { get; } = new("Go to Symbol in File", Shortcuts.GoToSymbol, w.languageServers.GoToSymbol)
        {
            Can = () => w.actions.File,
        };

        public AppAction FindUsages { get; } = new("Find Usages", Shortcuts.FindUsages, w.languageServers.FindUsages)
        {
            Can = () => w.actions.File,
        };

        // On a server's page, the folders it has seen; elsewhere, the places.
        public AppAction Back { get; } = new("Back", Shortcuts.Back, () => w.GoBack())
        {
            Can = () => w.tabBar.Selected is ServerPage ? w.server.CanGoBack : w.navigation.CanGoBack,
            Why = "nowhere to go back to",
        };

        public AppAction Forward { get; } = new("Forward", Shortcuts.Forward, () => w.GoForward())
        {
            Can = () => w.tabBar.Selected is ServerPage ? w.server.CanGoForward : w.navigation.CanGoForward,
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

        public AppAction PasteAsPlainText { get; } = Editing(w, "Paste as Plain Text", Shortcuts.PasteAsPlainText, EditorActions.PasteAsPlainText);

        public AppAction NewLineBelow { get; } = Editing(w, "New Line Below", Shortcuts.NewLineBelow, EditorActions.StartNewLine);

        public AppAction NewLineAbove { get; } = Editing(w, "New Line Above", Shortcuts.NewLineAbove, EditorActions.StartNewLineBefore);

        public AppAction DeleteToLineEnd { get; } = new("Delete to Line End", null, () => w.Active?.DeleteAlongLine(toEnd: true))
        {
            Can = () => w.actions.Source && !w.Active!.Editor.IsReadOnly,
        };

        public AppAction DeleteToLineStart { get; } = new("Delete to Line Start", null, () => w.Active?.DeleteAlongLine(toEnd: false))
        {
            Can = () => w.actions.Source && !w.Active!.Editor.IsReadOnly,
        };

        // Finding in the file.
        public AppAction FindInSelection { get; } = new("Find in Selection", Shortcuts.InSelection, () => w.Active?.FindInSelection(Nibbles.App.FindInFiles.FindInFilesPopup.Options))
        {
            Can = () => w.actions.Source,
        };

        public AppAction FindWordAtCaret{ get; } = new("Find Word at Caret", Shortcuts.FindWordAtCaret, () => w.Active?.FindAtCaret(forward: true, Nibbles.App.FindInFiles.FindInFilesPopup.Options))
        {
            Can = () => w.actions.Source,
        };

        public AppAction FindWordAtCaretBack { get; } = new("Find Previous Word at Caret", Shortcuts.FindWordAtCaretBack, () => w.Active?.FindAtCaret(forward: false, Nibbles.App.FindInFiles.FindInFilesPopup.Options))
        {
            Can = () => w.actions.Source,
        };

        // Moving around.
        public AppAction LastEdit { get; } = new("Last Edit Location", Shortcuts.LastEdit, w.GoToLastEdit);

        public AppAction NextUsage { get; } = new("Next Usage", Shortcuts.NextUsage, w.GoToNextUsage) { Can = () => w.actions.Source };

        public AppAction PreviousUsage { get; } = new("Previous Usage", Shortcuts.PreviousUsage, w.GoToPreviousUsage) { Can = () => w.actions.Source };

        public AppAction MethodDown { get; } = new("Method Down", null, w.GoToMethodDown) { Can = () => w.actions.Source };

        public AppAction MethodUp { get; } = new("Method Up", null, w.GoToMethodUp) { Can = () => w.actions.Source };

        // How the text is shown.
        public AppAction ZoomIn { get; } = new("Zoom In", Shortcuts.ZoomIn, () => w.Zoom(1)) { AlsoKeys = "Ctrl+Add" };

        public AppAction ZoomOut { get; } = new("Zoom Out", Shortcuts.ZoomOut, () => w.Zoom(-1)) { AlsoKeys = "Ctrl+Subtract" };

        public AppAction ZoomReset { get; } = new("Reset Zoom", Shortcuts.ZoomReset, () => w.Zoom(0)) { AlsoKeys = "Ctrl+NumPad0" };

        public AppAction Whitespace { get; } = new("Show Whitespace", null, () => w.modes.ToggleWhitespace()) { On = () => w.settings.ShowWhitespace };

        public AppAction VimKeys { get; } = new("Vim Keys", null, () => w.modes.ToggleVim()) { On = () => w.settings.VimKeys, PaletteOnly = true };

        // Files and the window.
        public AppAction GoToFile { get; } = new("Go to File…", Shortcuts.GoToFile, w.GoToFile) { OverShell = true, Needs = AFolder(w) };

        public AppAction RecentFiles { get; } = new(RecentFilesWords.Title, Shortcuts.RecentFiles, w.recentFiles.Show) { OverShell = true, Needs = AFolder(w) };

        public AppAction FindInFiles { get; } = new("Find in Files", Shortcuts.FindInFiles, () => w.FindInFiles(replace: false)) { OverShell = true, Needs = AFolder(w) };

        public AppAction ReplaceInFiles { get; } = new("Replace in Files", Shortcuts.ReplaceInFiles, () => w.FindInFiles(replace: true)) { OverShell = true, Needs = AFolder(w) };

        public AppAction OpenFolder { get; } = new("Open Folder…", Shortcuts.OpenFolder, () => w.OnOpenFolder(w, None));

        public AppAction TrustFolder { get; } = new(FolderTrustWords.Ask, null, () => UnawaitedWork.Observe(w.AskTrustAsync()))
        {
            Feature = AppFeatures.FolderTrust,
            There = () => w.FolderUntrusted,
        };

        public AppAction Clone { get; } = new("Clone Repository…", null, () => w.scm.Clone());

        public AppAction OpenFile { get; } = new("Open File…", Shortcuts.OpenFile, () => w.OnOpenFile(w, None));

        public AppAction NewUntitled { get; } = new("New Untitled File", Shortcuts.NewUntitled, () => w.tabBar.OpenUntitled())
        {
            Can = () => w.owner.KeptNothing is null,
            Why = w.owner.KeptNothing,
        };

        public AppAction NewFile { get; } = new("New File…", null, () => w.explorer.Create(folder: false)) { Needs = AFolder(w) };

        public AppAction Save { get; } = new("Save", Shortcuts.Save, w.SaveActive) { Can = () => w.actions.File };

        public AppAction SaveAll { get; } = new("Save All", null, () =>
        {
            w.tabBar.SaveAll();
            w.server.SaveAll();
        })
        { Can = () => w.tabBar.Count > 0 };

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

        public AppAction CloseToLeft { get; } = new("Close Tabs to the Left", null, () => w.tabBar.CloseOthers(w.tabBar.Selected!, onlyBefore: true))
        {
            Can = () => w.tabBar.Selected is { } tab && w.tabBar.All.TakeWhile(other => other != tab).Any(other => other is not TerminalTab),
        };

        public AppAction CompareFiles { get; } = new("Compare Files…", null, () => w.explorer.CompareChosen())
        {
            Can = () => w.explorer.ChosenFiles.Count > 0 || w.ActiveLocal is { IsUntitled: false },
            Palette = "Compare Files",
            PaletteOnly = true,
            Needs = AFolder(w),
        };

        // A file on a server copies its path there; the two that need a place on this computer say why they cannot.
        public AppAction CopyPath { get; } = new("Copy Path", null, () => w.CopyText(w.CopiablePath!)) { Can = () => w.CopiablePath is not null };

        public AppAction ShowInFileManager { get; } = new(Nibbles.Core.Files.FileManager.Words, null, () => w.ShowInFileManager(w.ShownPath!))
        {
            Can = () => w.ShownPath is not null,
            Why = ServerFilesWords.NotOnThisComputer,
        };

        public AppAction TerminalHere { get; } = new("Open Terminal Here", null, () => w.TerminalHere(w.ShownPath!))
        {
            Can = () => w.ShownPath is not null,
            Why = ServerFilesWords.NotOnThisComputer,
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

        public AppAction CheckForUpdates { get; } = new("Check for Updates", null, () => w.owner.Updates.CheckNow())
        {
            Can = () => w.owner.KeptNothing is null,
            Why = w.owner.KeptNothing,
        };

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

        /// <summary>One for each shell this system can have; each is there only where the last search found its shell.</summary>
        public IReadOnlyList<AppAction> NewShells { get; } = [.. TerminalShells.Known.Select(id =>
            new AppAction($"New {TerminalShells.Name(id)} Terminal", null, () => w.terminal.New(id)) { There = () => InstalledShells.Of(id) is not null })];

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
        { Can = () => w.actions.Repository, Palette = "Git: File History", Needs = ATrustedFolder(w) };
        public AppAction FindWindow { get; } = Showing(w, ToolWindowIds.Find);

        // Bookmarks: the numbered ones (digit 0 has no keys, as Ctrl+0 is Reset Zoom) are in the palette only.
        public AppAction ToggleBookmark { get; } = Marking(BookmarksWords.Toggle, Shortcuts.ToggleBookmark, w.bookmarks.Toggle,
            () => w.bookmarks.CanToggle, BookmarksWords.NeedsSavedFile);

        public AppAction NextBookmark { get; } = Marking(BookmarksWords.Next, Shortcuts.NextBookmark, () => w.bookmarks.Step(1),
            () => w.bookmarks.Any, BookmarksWords.NoBookmarks);

        public AppAction PreviousBookmark { get; } = Marking(BookmarksWords.Previous, Shortcuts.PreviousBookmark, () => w.bookmarks.Step(-1),
            () => w.bookmarks.Any, BookmarksWords.NoBookmarks);

        public AppAction ShowBookmarks { get; } = Showing(w, ToolWindowIds.Bookmarks, BookmarksWords.Show);

        private static readonly string?[] ToggleNumberedKeys =
        [
            null, Shortcuts.ToggleBookmark1, Shortcuts.ToggleBookmark2, Shortcuts.ToggleBookmark3, Shortcuts.ToggleBookmark4, Shortcuts.ToggleBookmark5,
            Shortcuts.ToggleBookmark6, Shortcuts.ToggleBookmark7, Shortcuts.ToggleBookmark8, Shortcuts.ToggleBookmark9,
        ];

        private static readonly string?[] GoToNumberedKeys =
        [
            null, Shortcuts.GoToBookmark1, Shortcuts.GoToBookmark2, Shortcuts.GoToBookmark3, Shortcuts.GoToBookmark4, Shortcuts.GoToBookmark5,
            Shortcuts.GoToBookmark6, Shortcuts.GoToBookmark7, Shortcuts.GoToBookmark8, Shortcuts.GoToBookmark9,
        ];

        /// <summary>Toggle Bookmark 0 to 9 and Go to Bookmark 0 to 9.</summary>
        public IReadOnlyList<AppAction> NumberedBookmarks { get; } = [.. Enumerable.Range(0, 10).SelectMany(digit => new[]
        {
            Marking(BookmarksWords.ToggleNumbered(digit), ToggleNumberedKeys[digit], () => w.bookmarks.ToggleNumbered(digit),
                () => w.bookmarks.CanToggle, BookmarksWords.NeedsSavedFile, paletteOnly: true),
            Marking(BookmarksWords.GoToNumbered(digit), GoToNumberedKeys[digit], () => w.bookmarks.GoToNumbered(digit),
                () => w.bookmarks.Has(digit), BookmarksWords.NoNumbered(digit), paletteOnly: true),
        })];

        public AppAction Settings { get; } = new("Settings…", Shortcuts.Settings, () => w.ShowSettings()) { OverShell = true };

        public AppAction GoToLine { get; } = new("Go to Line…", Shortcuts.GoToLine, w.ShowGoToLine) { Can = () => w.actions.File };

        public AppAction NewWindow { get; } = new("New Window", Shortcuts.NewWindow, w.NewWindow) { OverShell = true };

        public AppAction Exit { get; } = new("Exit", null, w.Close);

        // Git.
        public AppAction Commit { get; } = new("Commit…", null, () => w.tools.Show(ToolWindowIds.Git)) { Can = () => w.actions.Repository, Palette = "Git: Commit…", Needs = ATrustedFolder(w) };

        public AppAction CommitAndPush { get; } = new("Commit and Push…", null, () => w.scm.CommitAndPush()) { Can = () => w.actions.Repository, Palette = "Git: Commit and Push…", Needs = ATrustedFolder(w) };

        public AppAction Fetch { get; } = new("Fetch", null, () => w.scm.Run(GitJob.Fetch)) { Can = () => w.actions.Repository, Palette = "Git: Fetch", Needs = ATrustedFolder(w) };

        public AppAction Pull { get; } = new("Pull", null, () => w.scm.Run(GitJob.Pull)) { Can = () => w.actions.Repository, Palette = "Git: Pull", Needs = ATrustedFolder(w) };

        public AppAction Push { get; } = new("Push", null, () => w.scm.Run(GitJob.Push(w.scm.Status!)))
        {
            Can = () => w.scm.Status is not null,
            Palette = "Git: Push",
            Needs = ATrustedFolder(w),
        };

        public AppAction StopGit { get; } = new(GitWords.StopCommand, null, () => w.scm.Stop())
        {
            Can = () => w.scm.CanStop,
            Why = GitWords.StopWhy,
            Palette = GitWords.StopPalette,
        };

        public AppAction StashAll { get; } = new("Stash All Changes", null, () => w.scm.Run(GitJob.Stash(string.Empty)))
        {
            Can = () => w.scm.Status is { } s && s.Staged.Count + s.Unstaged.Count > 0,
            Palette = "Git: Stash All Changes",
            Needs = ATrustedFolder(w),
        };

        public AppAction PopStash { get; } = new("Pop Latest Stash", null, () => w.scm.Run(GitJob.Pop(w.scm.Stashes[0])))
        {
            Can = () => w.scm.Stashes.Count > 0,
            Palette = "Git: Pop Latest Stash",
            Needs = ATrustedFolder(w),
        };

        public AppAction DiscardChange { get; } = new("Discard Change at Caret", Shortcuts.DiscardChange, () => w.scm.DiscardAtCaret())
        {
            Can = () => w.actions.Repository && (w.actions.Source || w.tabBar.Selected is SourceControl.DiffTab { CanEdit: true }),
            Palette = "Git: Discard Change at Caret",
            Needs = ATrustedFolder(w),
        };

        public AppAction NewBranch { get; } = new("New Branch…", null, () => w.scm.NewBranch()) { Can = () => w.actions.Repository, Palette = "Git: New Branch…", Needs = ATrustedFolder(w) };

        public AppAction Branches { get; } = new("Branches…", null, () => w.scm.ShowBranches()) { Palette = "Git: Branches…", Needs = AFolder(w) };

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

        public AppAction PasteFromHistory { get; } = new(PasteHistoryWords.Title, Shortcuts.PasteFromHistory, w.ShowPasteHistory)
        {
            Can = () => w.actions.Source && !w.Active!.Editor.IsReadOnly,
            Why = PasteHistoryWords.NeedsEditableEditor,
        };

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
            PaletteOnly = true,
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

        public AppAction FoldRecursively { get; } = new("Fold Recursively", null, () => w.Active?.RunFold(EditorActions.FoldRecursively)) { Can = () => w.actions.Source };

        public AppAction UnfoldRecursively { get; } = new("Unfold Recursively", null, () => w.Active?.RunFold(EditorActions.UnfoldRecursively)) { Can = () => w.actions.Source };

        public AppAction FoldToDefinitions { get; } = new("Fold to Definitions", null, () => FoldByKind(w, EditorActions.FoldToDefinitions)) { Can = () => w.actions.Source };

        public AppAction FoldDocComments { get; } = new("Fold Doc Comments", null, () => FoldByKind(w, EditorActions.FoldDocComments)) { Can = () => w.actions.Source };

        public AppAction FoldLevel1 { get; } = Level(w, 1, Shortcuts.FoldLevel1);

        public AppAction FoldLevel2 { get; } = Level(w, 2, Shortcuts.FoldLevel2);

        public AppAction FoldLevel3 { get; } = Level(w, 3, Shortcuts.FoldLevel3);

        public AppAction FoldLevel4 { get; } = Level(w, 4, Shortcuts.FoldLevel4);

        public AppAction FoldLevel5 { get; } = Level(w, 5, Shortcuts.FoldLevel5);

        public AppAction NewConnection { get; } = new("New Connection…", null, () => w.connections.Edit(null))
        {
            Can = () => w.owner.KeptNothing is null,
            Why = w.owner.KeptNothing,
        };

        public AppAction About { get; } = new("About Nibbles", null, () => _ = Dialogs.ShowAsync<object>(new About.AboutWindow(w.ShowLicences), w));

        /// <summary>A command the editor does itself and hears the keys of; one that changes the text cannot run on text
        /// that is only read.</summary>
        private static AppAction Editing(MainWindow w, string name, string? keys, string action, bool changes = true) =>
            new(name, keys, () => w.Active?.Editor.TryExecute(action))
            {
                Can = () => w.actions.Source && (!changes || !w.Active!.Editor.IsReadOnly),
                Heard = false,
            };

        private static AppAction Level(MainWindow w, int level, string keys) =>
            new($"Fold to Level {level}", keys, () => w.Active?.FoldToLevel(level)) { Can = () => w.actions.Source };

        /// <summary>A fold by what the lines hold: the editor's kinds are asked for first, then its action runs.</summary>
        private static void FoldByKind(MainWindow w, string action)
        {
            if (w.Active is { } tab)
            {
                Passenger.Core.UnawaitedWork.Observe(FoldByKindAsync(tab, action));
            }
        }

        private static async Task FoldByKindAsync(Nibbles.Editor.EditorTab tab, string action)
        {
            await tab.FoldKindsAsync();
            tab.RunFold(action);
        }

        /// <summary>The command that brings a tool window into view: named and keyed as the window is.</summary>
        private static AppAction Showing(MainWindow w, string id, string? name = null)
        {
            ToolWindow window = w.tools[id];
            return new AppAction(name ?? window.Title, window.Keys, () => w.tools.Show(id)) { Palette = $"Show {window.Title}", OverShell = true };
        }

        /// <summary>A command that can run only where <paramref name="can"/> holds, and says <paramref name="why"/> where it cannot:
        /// as a greyed menu item's tip, and in the status bar when its keys are pressed.</summary>
        private static AppAction Marking(string name, string? keys, Action run, Func<bool> can, string why, bool paletteOnly = false) =>
            new(name, keys, run) { Can = can, Why = why, PaletteOnly = paletteOnly };

        /// <summary>Every command, the palette's order.</summary>
        public IReadOnlyList<AppAction> All => all ??=
        [
            RunScript, SetScriptArguments, RefreshFolder, FolderUp, TypePath, Reconnect, StopServerTransfer, SaveWithSudo, MarkdownPreview, FormatJson, Back, Forward, GoToSymbol, FindUsages, GoToDefinition, RenameSymbol, FormatDocument,
            GoToFile, RecentFiles, FindInFiles, ReplaceInFiles, OpenFolder, TrustFolder, Clone, OpenFile, NewUntitled, NewFile, Save, SaveAll, CloseTab, CloseAll, CloseOthers, CloseToRight, CloseToLeft, ReopenClosed, CompareFiles,
            CopyPath, ShowInFileManager, TerminalHere,
            SidePanel, MaximisePanel, HideAllPanels, ResetLayout, Terminal, Problems, NewTerminal, .. NewShells, Explorer, Git, Connections, Structure, LocalHistory, FindWindow, Settings, GoToLine, NewWindow,
            Commit, CommitAndPush, Fetch, Pull, Push, StopGit, StashAll, PopStash, DiscardChange, FileHistory, NewBranch, Branches,
            ToggleBookmark, NextBookmark, PreviousBookmark, ShowBookmarks, .. NumberedBookmarks,
            Undo, Redo, Cut, Copy, Paste, PasteFromHistory, SelectAll, Find, Replace, WordWrap, CommandPalette, NextTab, PreviousTab,
            QuickInfo, Complete, FoldAll, UnfoldAll, NewConnection,
            MoveLineUp, MoveLineDown, DuplicateLine, DeleteLine, JoinLines, ToggleCase, LineComment, BlockComment,
            NextOccurrence, AllOccurrences, CaretAbove, CaretBelow, ColumnMode, MatchBracket,
            PasteAsPlainText, NewLineBelow, NewLineAbove, DeleteToLineEnd, DeleteToLineStart,
            FindInSelection, FindWordAtCaret, FindWordAtCaretBack, LastEdit, NextUsage, PreviousUsage, MethodDown, MethodUp,
            FoldRecursively, UnfoldRecursively, FoldToDefinitions, FoldDocComments, FoldLevel1, FoldLevel2, FoldLevel3, FoldLevel4, FoldLevel5,
            ZoomIn, ZoomOut, ZoomReset, Whitespace, VimKeys, SwitchTab, SwitchTabBack, PinTab, NextProblem, PreviousProblem, CheckForUpdates, ReleaseNotes, ReportProblem, About, Exit,
        ];

        private IReadOnlyList<AppAction>? all;
    }
}
