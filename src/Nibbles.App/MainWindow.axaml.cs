using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Nibbles.Core;
using Nibbles.Terminal;
using Nibbles.App.Editors;
using Nibbles.App.Editors.LanguageServers;

using Nibbles.App.SourceControl;

using Nibbles.App.Terminals;

using Nibbles.App.Connections;

using Nibbles.App.FindInFiles;

using Nibbles.App.Explorer;

namespace Nibbles.App;

internal sealed partial class MainWindow : Window
{

    private readonly Settings settings;
    private readonly ObservableCollection<ITab> tabs = [];
    private readonly DispatcherTimer diskChanged = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private readonly SourceControlController scm;
    private readonly TerminalsController terminal;
    private readonly ConnectionsController connections;
    private readonly SearchController search;
    private readonly ExplorerController explorer;
    private readonly LanguageServersController languageServers;

    /// <summary>The open folder.</summary>
    private string Folder => explorer.Folder;
    private FileSystemWatcher? watcher;
    private GridLength sideWidth = new(Sizes.SidePanel);

    /// <summary>The strip button of the view the side panel holds.</summary>
    private Button sideButton = null!;

    public MainWindow(Settings settings, string folder)
    {
        this.settings = settings;
        InitializeComponent();
        sideButton = ExplorerStrip;
        Body.ColumnDefinitions[1].Width = sideWidth;
        Body.ColumnDefinitions[2].Width = new GridLength(Gaps.Tight);

        Tabs.ItemsSource = tabs;
        tabs.CollectionChanged += (_, _) => AllTabs.IsVisible = tabs.Count > 1;
        AllTabs.Click += (_, _) => ShowAllTabs();
        terminal = new TerminalsController(this, Terminals, TerminalSplitter, TerminalStrip, Work.RowDefinitions[1], Work.RowDefinitions[2]);
        connections = new ConnectionsController(this, Servers, terminal);
        search = new SearchController(this, FileSearch);
        explorer = new ExplorerController(this, Tree, FilterBox, Matches);
        languageServers = new LanguageServersController(this, Notice);
        // A password does not outlive the window that put it on the clipboard.
        Closed += (_, _) => connections.ClearCopiedSecret();
        scm = new SourceControlController(this, GitChanges, BranchButton, BranchName, BranchStatusPanel, BranchStatus, ChangesStatus);
        StartCommands();
        StartMenu();
        StartMoving();
        StartStatus();
        StartTips();
        Tabs.SelectionChanged += (_, _) => ShowActive();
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
            SaveAll();
            RememberSession();
        };
        Closing += OnClosing;
        Closed += (_, _) =>
        {
            watcher?.Dispose();
            languageServers.Dispose();
            terminal.Shutdown();
        };

        OpenFolder(folder);
        ShowActive();
    }

    private EditorTab? Active => Tabs.SelectedItem as EditorTab;

    public void OpenFile(string path)
    {
        EditorTab? tab = tabs.OfType<EditorTab>().FirstOrDefault(open => string.Equals(open.Path, path, StringComparison.OrdinalIgnoreCase));
        if (tab is null)
        {
            try
            {
                tab = EditorTab.Open(path, settings.FontSize);
            }
            catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                PathStatus.Text = $"Could not open {Path.GetFileName(path)}: {failed.Message}";
                return;
            }
            tab.Editor.WordWrap = settings.WordWrap;
            tab.Editor.TextArea.Caret.PositionChanged += (_, _) => ShowCaret();
            tab.PropertyChanged += (_, _) => ShowProblem();
            tab.RunRequested += selection => terminal.Run(tab, selection);
            tab.FileRequested += OpenFile;
            tab.ProblemChanged += (_, _) => ShowCaret();
            tabs.Add(tab);
            languageServers.Attach(tab);
        }
        Tabs.SelectedItem = tab;
    }

    /// <summary>Two letters for the project's badge: of its first two words, or its first two characters.</summary>
    internal static string Initials(string name)
    {
        string[] words = name.Split(['-', '_', '.', ' '], StringSplitOptions.RemoveEmptyEntries);
        return (words.Length > 1 ? $"{words[0][0]}{words[1][0]}" : name[..Math.Min(2, name.Length)]).ToUpperInvariant();
    }

    /// <summary>The way from the folder to a file, or the folder itself where there is none.</summary>
    private string Crumbs(string? path)
    {
        if (path is null)
        {
            return Folder;
        }
        string relative = Path.GetRelativePath(Folder, path);
        return relative.StartsWith("..") || Path.IsPathRooted(relative)
            ? path
            : relative.Replace(Path.DirectorySeparatorChar.ToString(), "  ›  ");
    }

    private void ShowAllTabs()
    {
        MenuFlyout menu = new() { Placement = PlacementMode.BottomEdgeAlignedRight };
        foreach (ITab tab in tabs)
        {
            // In a text block, so that an underscore in a name is not taken for an access key.
            MenuItem item = new() { Header = new TextBlock { Text = tab == Tabs.SelectedItem ? $"✓ {tab.Title}" : tab.Title } };
            item.Click += (_, _) => Tabs.SelectedItem = tab;
            menu.Items.Add(item);
        }
        menu.ShowAt(AllTabs);
    }

    private void OpenFolder(string folder)
    {
        explorer.Open(folder, scm.Decorations);
        terminal.Folder = folder;
        search.Folder = folder;
        connections.Show();
        string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
        ProjectName.Text = name.Length > 0 ? name : folder;
        ProjectInitials.Text = Initials(ProjectName.Text);
        Title = $"{name} - Nibbles";

        watcher?.Dispose();
        watcher = new FileSystemWatcher(folder) { IncludeSubdirectories = true, InternalBufferSize = 64 * 1024 };
        FileSystemEventHandler changed = (_, _) => Dispatcher.UIThread.Post(DiskChanged);
        watcher.Changed += changed;
        watcher.Created += changed;
        watcher.Deleted += changed;
        watcher.Renamed += (_, _) => Dispatcher.UIThread.Post(DiskChanged);
        watcher.EnableRaisingEvents = true;
        scm.Read();
    }

    /// <summary>Refreshes once the changes pause, without waiting for a busy folder to go quiet.</summary>
    private void DiskChanged()
    {
        if (!diskChanged.IsEnabled)
        {
            diskChanged.Start();
        }
    }

    private void Refresh()
    {
        explorer.Refresh();
        foreach (EditorTab tab in tabs.OfType<EditorTab>())
        {
            tab.CheckDisk();
        }
        scm.Read();
    }

    private void ShowActive()
    {
        EditorTab? tab = Active;
        EditorHost.Content = (Tabs.SelectedItem as ITab)?.View;
        (Tabs.SelectedItem as TerminalTab)?.Handle.Focus();
        Empty.IsVisible = Tabs.SelectedItem is null;
        if (Empty.IsVisible)
        {
            ShowWelcome();
        }
        Breadcrumbs.Children.Clear();
        if (tab is not null)
        {
            ShowBreadcrumbs(tab);
            tab.Focus();
            _ = scm.ReadMarksAsync(tab);
        }
        ShowDocument();
        ShowCaret();
        ShowProblem();
        ShowPreviewButton();
        RememberSession();
    }

    /// <summary>The path from the folder to the file. Each step lists what is beside it, to move to.</summary>
    private void ShowBreadcrumbs(EditorTab tab)
    {
        string relative = Path.GetRelativePath(Folder, tab.Path);
        bool inside = !relative.StartsWith("..") && !Path.IsPathRooted(relative);
        string current = inside ? Folder : Path.GetDirectoryName(tab.Path)!;
        List<(string Name, string Parent)> crumbs = [];
        if (inside)
        {
            // The folder itself first: its menu is what it holds.
            string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(Folder));
            crumbs.Add((name.Length > 0 ? name : Folder, Folder));
        }
        foreach (string part in Path.GetRelativePath(current, tab.Path).Split(Path.DirectorySeparatorChar))
        {
            crumbs.Add((part, current));
            current = Path.Combine(current, part);
        }
        foreach ((string part, string parent) in crumbs)
        {
            Button crumb = new() { Content = part, Classes = { StyleClasses.Flat }, Padding = Insets.Chip, FontSize = TextSizes.Caption };
            // Filled before it is shown: a menu filled as it opens stays an empty popup that takes the next click.
            crumb.Click += (_, _) =>
            {
                MenuFlyout menu = new() { Placement = PlacementMode.BottomEdgeAlignedLeft };
                Fill(menu.Items, parent);
                menu.Closed += (_, _) => Dispatcher.UIThread.Post(() => Active?.Editor.TextArea.Focus());
                menu.ShowAt(crumb);
            };
            if (Breadcrumbs.Children.Count > 0)
            {
                Breadcrumbs.Children.Add(new TextBlock { Text = "›", VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, Opacity = Fades.Dim });
            }
            Breadcrumbs.Children.Add(crumb);
        }
    }

    private void Fill(ItemCollection items, string folder)
    {
        items.Clear();
        foreach (FileSystemInfo entry in Workspace.Children(folder))
        {
            MenuItem item = new() { Header = entry is DirectoryInfo ? $"{entry.Name}{Path.DirectorySeparatorChar}" : entry.Name };
            if (entry is DirectoryInfo)
            {
                // A stand-in, filled as the submenu opens.
                item.Items.Add(new MenuItem());
                item.SubmenuOpened += (_, e) =>
                {
                    if (e.Source == item)
                    {
                        Fill(item.Items, entry.FullName);
                    }
                };
            }
            else
            {
                item.Click += (_, _) => OpenFile(entry.FullName);
            }
            items.Add(item);
        }
    }

    private void ShowDocument()
    {
        EditorTab? tab = Active;
        PathStatus.Text = Crumbs((Tabs.SelectedItem as ITab)?.Path);
        // What the status bar says of the text is read from its start: a large file is not copied for it.
        string? text = tab?.Sample;
        EolStatus.Text = text is null ? string.Empty : Workspace.LineEndings(text);
        EncodingStatus.Text = tab?.EncodingName;
        (bool tabsUsed, int size) = Workspace.Indentation(text ?? string.Empty);
        IndentStatus.Text = text is null ? string.Empty : tabsUsed ? "Tabs" : $"{size} spaces";
        LanguageStatus.Text = tab?.LanguageName;
        if (tab is not null)
        {
            // What the status bar's menu chose wins over what the text suggests.
            (bool tabsChosen, int sizeChosen) = tab.IndentOverride ?? (tabsUsed, size);
            IndentStatus.Text = tabsChosen ? "Tabs" : $"{sizeChosen} spaces";
            tab.Editor.Options.IndentationSize = sizeChosen;
            tab.Editor.Options.ConvertTabsToSpaces = !tabsChosen;
        }
    }

    private void ShowCaret()
    {
        CaretStatus.Text = Active is { } tab ? $"{tab.Editor.TextArea.Caret.Line}:{tab.Editor.TextArea.Caret.Column}" : string.Empty;
        // A JSON file's mistake is told where its path is.
        string? path = Crumbs((Tabs.SelectedItem as ITab)?.Path);
        PathStatus.Text = Active?.JsonProblem is { } problem
            ? $"Line {problem.Line}, column {problem.Column}: {problem.Message}"
            : path;
    }

    private void ShowProblem()
    {
        EditorTab? tab = Active;
        if (tab?.Problem is not null)
        {
            Notice.Show(tab.Problem, BannerKind.Warning,
                ("Reload from disk", () => OnReload(this, new RoutedEventArgs())),
                ("Overwrite", () => OnOverwrite(this, new RoutedEventArgs())));
        }
        else if (tab?.NoticeAction is { } action)
        {
            Notice.Show(tab.Notice, BannerKind.Notice, action);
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
        if (e.Key == Key.Z && e.KeyModifiers == KeyModifiers.Alt && e.Source is not TerminalView)
        {
            e.Handled = true;
            ToggleWordWrap();
            return;
        }
        if (e.Key == Key.F && e.KeyModifiers == (KeyModifiers.Shift | KeyModifiers.Alt) && e.Source is not TerminalView)
        {
            e.Handled = true;
            languageServers.FormatDocument();
            return;
        }
        if (e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift) && e.Source is not TerminalView)
        {
            Action? view = e.Key switch
            {
                Key.P => ShowCommands,
                Key.F => FindInFiles,
                Key.E => () => ShowView(ExplorerStrip),
                Key.G => () => ShowView(GitStrip),
                Key.V => TogglePreview,
                Key.T => ReopenClosed,
                Key.Tab => ReopenClosed,
                Key.N => NewWindow,
                _ => null,
            };
            if (view is not null)
            {
                e.Handled = true;
                view();
                return;
            }
        }
        if (e.KeyModifiers != KeyModifiers.Control || e.Source is TerminalView)
        {
            return;
        }
        Action? action = e.Key switch
        {
            Key.S => () => Active?.Save(),
            Key.W => () => Close(Tabs.SelectedItem as ITab),
            Key.O => () => OnOpenFile(this, new RoutedEventArgs()),
            Key.K => () => OnOpenFolder(this, new RoutedEventArgs()),
            Key.B => () => ShowSidePanel(!SidePanel.IsVisible),
            Key.P => GoToFile,
            Key.G => GoToLine,
            Key.Q => () => Active?.Hover.ShowAtCaret(),
            Key.H => () => Active?.Find(replace: true),
            Key.OemComma => ShowSettings,
            Key.PageDown => () => MoveTab(1),
            Key.PageUp => () => MoveTab(-1),
            _ => null,
        };
        if (action is not null)
        {
            e.Handled = true;
            action();
        }
    }

    private async void OnOpenFolder(object? sender, RoutedEventArgs e)
    {
        var picked = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "Open Folder" });
        if (picked is [var folder] && folder.TryGetLocalPath() is { } path)
        {
            OpenFolderAt(path);
        }
    }

    private void OpenFolderAt(string path)
    {
        if (!Directory.Exists(path) || !CanLeave())
        {
            return;
        }
        RememberSession();
        restoring = true;
        // Terminals in the tab bar go back to the panel: they belong to no folder.
        foreach (TerminalTab terminal in tabs.OfType<TerminalTab>().ToList())
        {
            MoveToPanel(terminal, show: false);
        }
        tabs.Clear();
        closed.Clear();
        OpenFolder(path);
        restoring = false;
        ShowActive();
        RestoreTabs();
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

    private void SaveAll()
    {
        foreach (EditorTab tab in tabs.OfType<EditorTab>())
        {
            tab.Save();
        }
        foreach (DiffTab diff in tabs.OfType<DiffTab>())
        {
            diff.Save();
        }
    }

    /// <summary>Saves everything; false when edits could not be saved.</summary>
    private bool CanLeave()
    {
        SaveAll();
        if (tabs.OfType<EditorTab>().FirstOrDefault(tab => tab.Dirty) is { } unsaved)
        {
            Tabs.SelectedItem = unsaved;
            return false;
        }
        return true;
    }

    private async void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (CanLeave())
        {
            RememberSession();
            return;
        }
        e.Cancel = true;
        if (await Dialogs.ConfirmAsync(this, "Unsaved changes", "Some edits could not be saved. Close and lose them?", "Close anyway"))
        {
            foreach (EditorTab tab in tabs.OfType<EditorTab>())
            {
                tab.Abandon();
            }
            Close();
        }
    }

    private async void Close(ITab? closing)
    {
        switch (closing)
        {
            case TerminalTab terminal:
                CloseTerminalTab(terminal);
                return;
            case DiffTab diff:
                diff.Save();
                diff.Abandon();
                RemoveTab(diff);
                return;
            case not EditorTab:
                return;
        }
        EditorTab tab = (EditorTab)closing!;
        tab.Save();
        if (tab.Dirty && !await Dialogs.ConfirmAsync(this, "Unsaved changes",
            $"{tab.Name} could not be saved. Close it and lose the edits?", "Close anyway"))
        {
            return;
        }
        Closed_Remember(tab);
        Remove(tab);
    }

    private void Remove(EditorTab tab)
    {
        tab.Abandon();
        int index = tabs.IndexOf(tab);
        bool active = tab == Active;
        tabs.Remove(tab);
        if (active && tabs.Count > 0)
        {
            Tabs.SelectedIndex = Math.Min(index, tabs.Count - 1);
        }
        ShowActive();
    }

    private void OnCloseTab(object? sender, RoutedEventArgs e) => Close((sender as Control)?.DataContext as ITab);


    private void OnTabPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsMiddleButtonPressed)
        {
            Close((sender as Control)?.DataContext as ITab);
            e.Handled = true;
        }
    }

    private void OnStrip(object? sender, RoutedEventArgs e)
    {
        Button button = (Button)sender!;
        if (button == TerminalStrip)
        {
            terminal.Toggle();
            return;
        }
        if (button.Classes.Contains(StyleClasses.Active) && SidePanel.IsVisible)
        {
            ShowSidePanel(false);
            return;
        }
        sideButton = button;
        ShowSidePanel(true);
        ExplorerView.IsVisible = button == ExplorerStrip;
        GitChanges.IsVisible = button == GitStrip;
        Servers.IsVisible = button == ConnectionsStrip;
        PanelActions.Content = button == ConnectionsStrip ? Servers.Actions : GitChanges.Actions;
        PanelActions.IsVisible = button == GitStrip || button == ConnectionsStrip;
        if (button == ConnectionsStrip)
        {
            connections.Show();
        }
        FileSearch.IsVisible = button == SearchStrip;
        PanelTitle.Text = AutomationProperties.GetName(button);
        if (button == SearchStrip)
        {
            search.Start(null);
        }
        if (button == GitStrip)
        {
            scm.Read();
        }
    }

    private void ShowSidePanel(bool shown)
    {
        ColumnDefinition column = Body.ColumnDefinitions[1];
        if (!shown && SidePanel.IsVisible)
        {
            sideWidth = column.Width;
        }
        column.Width = shown ? sideWidth : new GridLength(0);
        SidePanel.IsVisible = shown;
        Splitter.IsVisible = shown;
        foreach (Button button in new[] { ExplorerStrip, SearchStrip, GitStrip, ConnectionsStrip })
        {
            // Nothing is picked out while the panel is away.
            button.Classes.Set(StyleClasses.Active, shown && button == sideButton);
        }
    }

    private void OnMinimize(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximize(object? sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnClose(object? sender, RoutedEventArgs e) => Close();

    private void Try(Action work)
    {
        try
        {
            work();
            Refresh();
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            PathStatus.Text = failed.Message;
        }
    }
}
