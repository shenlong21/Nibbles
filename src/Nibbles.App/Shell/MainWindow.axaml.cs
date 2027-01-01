using Nibbles.App.Preferences;
using Nibbles.App.PathBar;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Nibbles.Terminal;
using Nibbles.Editor;
using Nibbles.Core.Text;

using Nibbles.App.SourceControl;

using Nibbles.App.Terminals;

using Nibbles.App.Connections;
using Nibbles.App.ScriptArguments;
using Nibbles.App.ServerFiles;
using Nibbles.App.ServerScripts;

using Nibbles.App.History;
using Nibbles.App.Results;
using Nibbles.App.Structure;
using Nibbles.App.FindInFiles;
using Nibbles.App.Navigation;

using Nibbles.App.Bookmarks;
using Nibbles.App.PasteHistory;
using Nibbles.App.RecentFiles;
using Nibbles.App.Explorer;
using Nibbles.App.Problems;
using Nibbles.Core.Files;
using Nibbles.App.LanguageServers;

using Nibbles.App.Modes;
using Nibbles.App.Windows;
using Passenger.Editor;

namespace Nibbles.App.Shell;

internal sealed partial class MainWindow : Window
{

    /// <summary>The title of a window with no folder, and what follows the folder's name in one with a folder.</summary>
    private const string AppTitle = "Nibbles";

    private readonly Settings settings;
    private readonly DispatcherTimer diskChanged = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private readonly TabsController tabBar;
    private readonly PathBarController pathBar;
    private readonly SourceControlController scm;
    private readonly TerminalsController terminal;
    private readonly ProblemsController problems;
    private readonly ConnectionsController connections;
    private readonly SearchController search;
    private readonly ExplorerController explorer;
    private readonly LanguageServersController languageServers;

    /// <summary>The language servers' feature, which tests show usages through without a server.</summary>
    internal LanguageServersController LanguageServers => languageServers;

    /// <summary>The open folder; null in a window with none.</summary>
    private string? Folder => explorer.Folder;
    private FileSystemWatcher? watcher;

    /// <summary>A window on a folder, or with none of its own (null); only its owner makes one
    /// (<see cref="WindowsController.Make"/>).</summary>
    public MainWindow(WindowsController owner, string? folder)
    {
        this.owner = owner;
        settings = owner.Settings;
        InitializeComponent();

        navigation = new NavigationController(this);
        modes = new ModesController(this, settings);
        tabBar = new TabsController(this, Tabs, AllTabs);
        Tabs.ItemTemplate = TabHeader.Template(tabBar.Close);
        pathBar = new PathBarController(Breadcrumbs, this);
        StartToolWindows();
        terminal = new TerminalsController(this, Terminals);
        server = new ServerFilesController(this);
        connections = new ConnectionsController(this, connectionsPanel, terminal, server, owner.Connections);
        search = new SearchController(this);
        results = new ResultsController(this, resultsView);
        history = new HistoryController(this, historyView, settings);
        structure = new StructureController(this, structureView);
        explorer = new ExplorerController(this, explorerView);
        bookmarks = new BookmarksController(this, bookmarksView);
        recentFiles = new RecentFilesController(this);
        pasteHistory = new PasteHistoryController(this);
        languageServers = new LanguageServersController(this, Notice);
        scriptArguments = new ScriptArgumentsController(this);
        scripts = new ServerScriptsController(this, server, connections, scriptArguments);
        StartStatusBar();
        scm = new SourceControlController(this, gitPanel, BranchButton, BranchName, branchStatus, changesStatus, settings);
        problems = new ProblemsController(this, problemsView, problemsStatus);
        StartActions();
        StartCommands();
        StartPasteHistory();
        StartMenu();
        StartMoving();
        StartContextMenus();
        StartNavigation();
        StartStatus();
        StartTips();
        StartScriptArguments();
        StartFolderTrust();
        Tabs.SelectionChanged += (_, _) => ShowActive();
        // The bar's empty room, not a list's row: what a row hears is ListKeys's.
        TabStrip.AddHandler(InputElement.DoubleTappedEvent, OnTabBarDoubleTapped);
        TitleBar.PointerPressed += (_, e) =>
        {
            if (e.Source is Visual source && source.FindAncestorOfType<Button>(true) is null
                && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                if (e.ClickCount == 2)
                {
                    OnMaximize(this, new RoutedEventArgs());
                }
                else
                {
                    BeginMoveDrag(e);
                }
            }
        };
        AddHandler(KeyDownEvent, OnShortcut, RoutingStrategies.Tunnel);

        diskChanged.Tick += (_, _) =>
        {
            diskChanged.Stop();
            Refresh();
        };
        Activated += (_, _) => Refresh();
        Deactivated += (_, _) =>
        {
            tabBar.SaveAll();
            RememberSession();
        };
        StartSettings();
        // Another theme may bring its own arrangement and size of code.
        Themes.Changed += FollowTheme;
        FollowTheme();
        Closing += OnClosing;
        Closed += (_, _) =>
        {
            try
            {
                LetGo();
            }
            finally
            {
                // Whatever went wrong, a closed window holds no folder and takes no start.
                owner.Closed(this);
            }
        };

        OpenFolder(folder);
        ShowActive();
    }

    private EditorTab? Active => tabBar.ActiveEditor;

    /// <summary>Saves the file in front; an untitled one asks where to keep it.</summary>
    private async void SaveActive()
    {
        if (Active is not { } tab)
        {
            return;
        }
        if (tab.IsUntitled)
        {
            await tabBar.SaveUntitledAsync(tab);
        }
        else if (tab.IsRemote)
        {
            await server.SaveAsync(tab);
        }
        else
        {
            tab.Save();
        }
    }

    /// <summary>What the status bar says of the tab in front: its way from the folder, or an untitled file's name. A server's
    /// page or file says nothing here (its path is the page's crumbs and the path bar's), so it can never be stale.</summary>
    private string Where(ITab? tab) => tab is EditorTab { IsUntitled: true } untitled ? untitled.Name : IsServer(tab) ? string.Empty : Crumbs(tab?.Path);

    /// <summary>A double click on the bar's empty room opens an untitled file, as a double click on a tab or its buttons
    /// does not.</summary>
    private void OnTabBarDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Visual source && !source.GetSelfAndVisualAncestors().Any(part => part is ListBoxItem or Button))
        {
            tabBar.OpenUntitled();
            e.Handled = true;
        }
    }

    public void OpenFile(string path) => tabBar.Open(path);

    /// <summary>The way from the folder to a file, or the folder itself where there is none. With no folder open a file's
    /// whole path, and nothing where there is none.</summary>
    private string Crumbs(string? path)
    {
        if (Folder is not { } folder)
        {
            return path ?? string.Empty;
        }
        if (path is null)
        {
            return folder;
        }
        string relative = Path.GetRelativePath(folder, path);
        return relative.StartsWith("..") || Path.IsPathRooted(relative)
            ? path
            : relative.Replace(Path.DirectorySeparatorChar.ToString(), "  ›  ");
    }

    /// <summary>Puts the window on a folder, or (null) on none.</summary>
    internal void OpenFolder(string? folder)
    {
        // Leaving one folder for another drops what was found in it; a window given its first folder keeps it.
        bool leaving = Folder is not null;
        explorer.Open(folder, scm.Decorations);
        terminal.Folder = folder;
        search.Folder = folder;
        if (leaving)
        {
            results.Clear();
        }
        connectionsPanel.NoFolder = folder is null;
        connections.Show();
        explorer.ShowTree();
        ShowProject(folder);
        explorer.ClearFilter();

        watcher?.Dispose();
        watcher = null;
        if (folder is not null)
        {
            Watch(folder);
        }
        scm.Read();
        if (folder is not null)
        {
            owner.FolderTrust.Opened(this, folder);
        }
    }

    /// <summary>Says which folder is open in the title and on the project button, and has what needs one greyed, or saying
    /// that none is open, where there is none.</summary>
    private void ShowProject(string? folder)
    {
        bool none = folder is null;
        if (folder is null)
        {
            ProjectName.Text = NoFolderWords.ProjectButton;
            Title = AppTitle;
        }
        else
        {
            string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
            ProjectName.Text = name.Length > 0 ? name : folder;
            ProjectInitials.Text = ProjectNames.Initials(ProjectName.Text);
            Title = $"{name} - {AppTitle}";
        }
        ProjectBadge.IsVisible = !none;
        gitPanel.NoFolder = none;
        resultsView.NoFolder = none;
        Empty.NoFolder = none;
        BranchButton.IsEnabled = !none;
        ToolTip.SetShowOnDisabled(BranchButton, true);
        if (none)
        {
            Tips.Greyed(BranchButton, BranchTip, null, NoFolderWords.Why);
        }
        else
        {
            Tips.Set(BranchButton, BranchTip);
        }
        ActionButtons.Grey(SearchButton, actions.FindInFiles);
    }

    private void Watch(string folder)
    {
        try
        {
            watcher = new FileSystemWatcher(folder) { IncludeSubdirectories = true, InternalBufferSize = 64 * 1024 };
            FileSystemEventHandler changed = (_, _) => Dispatcher.UIThread.Post(DiskChanged);
            watcher.Changed += changed;
            watcher.Created += changed;
            watcher.Deleted += changed;
            watcher.Renamed += (_, _) => Dispatcher.UIThread.Post(DiskChanged);
            watcher.EnableRaisingEvents = true;
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // Gone meanwhile, may not be listed, or the system has no more watches: the folder opens all the same, and is
            // read again as the window comes to the front.
            watcher?.Dispose();
            watcher = null;
            StatusBar.Said = $"Changes made elsewhere to {folder} are not followed: {failed.Message}";
        }
    }

    /// <summary>Refreshes once the changes pause, without waiting for a busy folder to go quiet.</summary>
    private void DiskChanged()
    {
        // A change posted before the window closed must not start the timer again.
        if (!diskChanged.IsEnabled && !closedDown)
        {
            diskChanged.Start();
        }
    }

    private void Refresh()
    {
        explorer.Refresh();
        foreach (EditorTab tab in tabBar.All.OfType<EditorTab>())
        {
            tab.CheckDisk();
        }
        scm.Read();
    }

    private void ShowActive()
    {
        if (closedDown)
        {
            return;
        }
        EditorTab? tab = Active;
        EditorHost.Content = tabBar.Selected?.View;
        (tabBar.Selected as TerminalTab)?.Handle.Focus();
        Empty.IsVisible = tabBar.Selected is null;
        if (Empty.IsVisible)
        {
            ShowWelcome();
        }
        // A page has its own crumbs, so the window's bar folds away; a remote file's path is shown as it is on the server.
        PathRow.IsVisible = tabBar.Selected is not ServerPage;
        if (server.RemotePathOf(tabBar.Selected) is { } remote)
        {
            pathBar.ShowRemote(remote);
        }
        else
        {
            pathBar.Show(ShownPath);
        }
        if (tab is not null)
        {
            // A restored tab comes to the front without being used: it does not reorder the recent files.
            if (!restoring && !tab.IsUntitled && !tab.IsRemote)
            {
                recentFiles.Shown(tab.Path);
            }
            tab.Focus();
            if (!tab.IsRemote)
            {
                _ = scm.ReadMarksAsync(tab);
            }
        }
        ShowServerStatus();
        ShowSudoState();
        GreyArrows();
        ShowDocument();
        ShowCaret();
        modes.Show();
        ShowProblem();
        problems.Follow();
        structure.Follow();
        explorer.Follow();
        history.Refresh();
        ShowPreviewButton();
        ShowArgumentsButton();
        RememberSession();
    }

    private void ShowDocument()
    {
        EditorTab? tab = Active;
        // A file on a server is no place Back returns to.
        navigation.Shown(tab is { IsRemote: false } ? tab : null);
        StatusBar.Said = Where(tabBar.Selected);
        // What the status bar says of the text is read from its start: a large file is not copied for it.
        string? text = tab?.Sample;
        eolStatus.Text = text is null ? string.Empty : Workspace.LineEndings(text);
        encodingStatus.Text = tab?.EncodingName;
        indentStatus.Text = string.Empty;
        languageStatus.Text = tab?.LanguageName;
        if (tab is not null)
        {
            // An .editorconfig may have been changed since the tab was last shown.
            tab.ReadConventions();
            Passenger.Text.IndentOptions indent = tab.Indent;
            indentStatus.Text = Indentation.Said(indent.UseTabs, indent.Size, tab.IndentSource);
            indentStatus.Tip = tab.IndentSource == IndentSource.EditorConfig && tab.IndentFrom is { } from
                ? $"Indentation from {from}: click to change"
                : "Indentation: click to change";
            tab.Editor.Indent = indent;
        }
    }

    private static string CaretSaid(CodeEditor editor)
    {
        IReadOnlyList<Passenger.Text.Selection> all = editor.Selections.Items;
        Passenger.Text.TextSnapshot text = editor.Document.Snapshot;
        return CaretWords.Of(editor.CaretPosition.Line + 1, editor.CaretPosition.Column + 1, all.Count, all.Sum(one => one.Length),
            all.Where(one => !one.IsEmpty).Sum(one => text.GetLineFromOffset(one.End - 1) - text.GetLineFromOffset(one.Start) + 1));
    }

    private void ShowCaret()
    {
        caretStatus.Text = Active is { } tab ? CaretSaid(tab.Editor) : string.Empty;
        // A JSON file's mistake is told where its path is.
        string? path = Where(tabBar.Selected);
        StatusBar.Said = Active?.JsonProblem is { } problem
            ? $"Line {problem.Line}, column {problem.Column}: {problem.Message}"
            : path;
    }

    private void ShowProblem()
    {
        EditorTab? tab = Active;
        if (tab is { IsRemote: true, Problem: not null })
        {
            ShowRemoteProblem(tab);
        }
        else if (tab?.Problem is not null)
        {
            Notice.Show(tab.Problem, BannerKind.Warning,
                ("Reload from disk", () => OnReload(this, new RoutedEventArgs())),
                ("Overwrite", () => OnOverwrite(this, new RoutedEventArgs())));
        }
        else if (windowNotice is { } kept)
        {
            // What is of the window, not of the tab in front: ahead of every other notice until dismissed.
            Notice.Show(kept, BannerKind.Warning, (WindowsWords.Dismiss, DismissNotice));
        }
        else if (tab?.NoticeAction is { } action)
        {
            Notice.Show(tab.Notice, BannerKind.Notice, action);
        }
        else if (tab?.Notice is null && scriptArguments.Notice(tab) is { } arguments)
        {
            Notice.Show(arguments.Text, BannerKind.Notice, (ScriptArgumentsWords.Clear, arguments.Clear));
        }
        else if (tab?.Notice is null && languageServers.ShowNotice(tab))
        {
            // A language server's notice is shown where nothing more pressing is to be said.
        }
        else
        {
            Notice.Show(tab?.Notice, BannerKind.Notice);
        }
    }

    private void OnShortcut(object? sender, KeyEventArgs e)
    {
        if (HearSecondKey(e))
        {
            return;
        }
        // The key left of 1, by where it is as well as by what the layout calls it.
        if ((e.PhysicalKey == PhysicalKey.Backquote || e.Key == Key.OemTilde) && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            e.Handled = true;
            terminal.Key(e.KeyModifiers.HasFlag(KeyModifiers.Shift), Terminals.IsKeyboardFocusWithin);
            return;
        }
        if (e.Source is not TerminalView)
        {
            languageServers.OnKey(e, out bool served);
            if (served)
            {
                e.Handled = true;
                return;
            }
        }
        HearAction(e, inShell: e.Source is TerminalView);
    }

    /// <summary>Asks the person for a folder; a test puts its own answer here, where no system dialog can be shown.</summary>
    internal Func<Task<string?>>? FolderPicker { get; set; }

    private async void OnOpenFolder(object? sender, RoutedEventArgs e)
    {
        string? path = await PickFolderAsync();
        if (path is not null)
        {
            ChooseWindow(path);
        }
    }

    private async Task<string?> PickFolderAsync()
    {
        if (FolderPicker is { } own)
        {
            return await own();
        }
        var picked = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "Open Folder" });
        return picked is [var folder] ? folder.TryGetLocalPath() : null;
    }

    /// <summary>Opens a folder here or in a new window, as the person says or has said. A window with nothing open takes it
    /// without asking: there is nothing to keep.</summary>
    private async void ChooseWindow(string path)
    {
        // A folder another window has comes forward there, asking nothing here; its own is not read again.
        if (!Directory.Exists(path) || owner.BringForward(this, path) || IsOwn(path))
        {
            return;
        }
        string where = settings.OpenFolders;
        // Nothing is being left in a window with no folder, so it takes one without asking, whatever is open in it.
        if (Folder is null || !tabBar.All.Any())
        {
            where = "Here";
        }
        else if (where == "Ask")
        {
            CheckBox never = Dialogs.NeverAgain();
            string? answer = await Dialogs.ChooseAsync(this, "Open Folder", $"Open {path} in this window, or in a new one?",
                ["This Window", "New Window"], never);
            if (answer is null)
            {
                return;
            }
            where = answer == "This Window" ? "Here" : "New";
            if (never.IsChecked == true)
            {
                settings.Change(Declared.OpenFolders, where);
            }
        }
        if (where == "New")
        {
            owner.OpenInNewWindow(path, this);
        }
        else
        {
            OpenFolderAt(path);
        }
    }

    /// <summary>Whether this is the folder the window has, whichever way it is named.</summary>
    private bool IsOwn(string path) => Folder is { } own && Paths.Same(Paths.Real(own), Paths.Real(path));

    private void OpenFolderAt(string path) => Passenger.Core.UnawaitedWork.Observe(OpenFolderAtAsync(path));

    private async Task OpenFolderAtAsync(string path)
    {
        if (!Directory.Exists(path) || IsOwn(path))
        {
            return;
        }
        if (Folder is null)
        {
            // At once, with nothing awaited: a second folder asked for finds this window on the first.
            if (!owner.BringForward(this, path))
            {
                TakeFirstFolder(path);
            }
            return;
        }
        // A changed file on a server asks first; nothing changed asks nothing, and the folder is left at once.
        // Asked of the owner again after the questions: a start may have given another window the folder meanwhile.
        if (!await server.ConfirmLeaveAsync() || !tabBar.CanLeave() || owner.BringForward(this, path))
        {
            return;
        }
        RememberSession();
        restoring = true;
        // Terminals in the tab bar go back to the panel: they belong to no folder.
        foreach (TerminalTab terminal in tabBar.All.OfType<TerminalTab>().ToList())
        {
            MoveToPanel(terminal, show: false);
        }
        tabBar.Clear();
        OpenFolder(path);
        LoadBookmarks();
        LoadRecentFiles();
        // The folder's tabs are read before anything shown writes its (empty) state over them.
        RestoreTabs();
        restoring = false;
        ShowActive();
    }

    /// <summary>Gives a window with no folder its first one. Nothing is left, so nothing is asked and no tab is closed:
    /// what is open or typed stays, and what needs a folder takes this one.</summary>
    private void TakeFirstFolder(string path)
    {
        // Nothing is written as the folder's until its own state is read, or an empty one would go over it.
        restoring = true;
        List<string> stayed;
        try
        {
            OpenFolder(path);
            stayed = MoveUntitled(path);
            bookmarks.Adopt(Session.For(path)?.Bookmarks);
            LoadRecentFiles();
            // The files open already count as lately used here, the one in front last; those outside are left out.
            foreach (EditorTab tab in tabBar.Recent.Reverse().OfType<EditorTab>().Where(tab => !tab.IsUntitled && !tab.IsRemote))
            {
                recentFiles.Shown(tab.Path);
            }
            languageServers.Reroot();
            RestoreTabs(adding: true);
        }
        finally
        {
            // Left on, nothing of the window would be kept again.
            restoring = false;
        }
        ShowActive();
        if (stayed.Count > 0)
        {
            ShowNotice(string.Join(' ', stayed));
        }
    }

    /// <summary>Moves the window's untitled files to the folder's place, each saved first and never over another: a number
    /// taken there gets the next free one. One that cannot be saved or moved stays where it was, still open, and is said.</summary>
    private List<string> MoveUntitled(string folder)
    {
        List<string> stayed = [];
        foreach (EditorTab tab in tabBar.All.OfType<EditorTab>().Where(tab => tab.IsUntitled).ToList())
        {
            string from = tab.Path;
            if (tab.MoveUntitled(folder, taken => tabBar.All.OfType<EditorTab>().Any(other => other != tab && other.UntitledNumber == taken)) is { } why)
            {
                stayed.Add(NoFolderWords.NotMoved(tab.Name, why));
            }
            navigation.Moved(from, tab.Path);
        }
        return stayed;
    }

    private async void OnOpenFile(object? sender, RoutedEventArgs e)
    {
        var picked = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "Open File" });
        if (picked is [var file] && file.TryGetLocalPath() is { } path)
        {
            OpenFile(path);
        }
    }

    private void OnReload(object? sender, RoutedEventArgs e) => Active?.Reload();

    private void OnOverwrite(object? sender, RoutedEventArgs e) => Active?.Overwrite();

    private void OnMaximize(object? sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Try(Action work)
    {
        try
        {
            work();
            Refresh();
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            StatusBar.Said = failed.Message;
        }
    }
}
