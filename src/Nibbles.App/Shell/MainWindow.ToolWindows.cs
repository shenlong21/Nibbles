using Nibbles.App.Bookmarks;
using Nibbles.App.Connections;
using Nibbles.App.Docking;
using Nibbles.App.Explorer;
using Nibbles.App.History;
using Nibbles.App.Problems;
using Nibbles.App.Results;
using Nibbles.App.SourceControl;
using Nibbles.App.Structure;

namespace Nibbles.App.Shell;

/// <summary>The window's tool windows, each declared once: the <see cref="ToolHost"/> makes their stripe buttons, their
/// pane's header and their switching from these.</summary>
internal sealed partial class MainWindow
{
    private readonly ExplorerView explorerView = new();
    private readonly GitPanel gitPanel = new();
    private readonly ConnectionsPanel connectionsPanel = new();
    private readonly ProblemsView problemsView = new();
    private readonly StructureView structureView = new();
    private readonly HistoryView historyView = new();
    private readonly ResultsView resultsView = new();
    private readonly BookmarksView bookmarksView = new();
    private ToolHost tools = null!;

    /// <summary>The window's tool windows, for the tests that look at where they stand and how they are laid.</summary>
    internal ToolHost Tools => tools;

    /// <summary>The button a panel shows while no folder is open.</summary>
    private void OpenFolderFromPanel() => OnOpenFolder(this, new Avalonia.Interactivity.RoutedEventArgs());

    private void StartToolWindows()
    {
        explorerView.OpenFolderRequested += OpenFolderFromPanel;
        gitPanel.OpenFolderRequested += OpenFolderFromPanel;
        resultsView.OpenFolderRequested += OpenFolderFromPanel;
        tools = new ToolHost(Body, (Stripe, SidePanel, Splitter), (RightStripe, RightPanel, RightSplitter), BottomPanel, BottomSplitter, Work)
        {
            ResetLayout = () => actions.ResetLayout.Run(),
        };
        tools.Add(new ToolWindow(ToolWindowIds.Explorer, "Explorer", IconKeys.Explorer, ToolPlace.Side)
        {
            Keys = Shortcuts.Explorer,
            View = explorerView,
            HeaderActions = explorerView.Actions,
            Options = () => explorer.OptionItems(),
            // Its row for the file in front is chosen while it is away, and brought into view as it opens.
            Shown = () => explorer.Follow(),
        });
        tools.Add(new ToolWindow(ToolWindowIds.Git, "Source Control", IconKeys.Branch, ToolPlace.Side)
        {
            Keys = Shortcuts.Git,
            View = gitPanel,
            HeaderActions = gitPanel.Actions,
            Options = () => gitPanel.OptionItems(),
            Shown = () => scm.Read(),
        });
        tools.Add(new ToolWindow(ToolWindowIds.Connections, "Connections", IconKeys.Server, ToolPlace.Side)
        {
            View = connectionsPanel,
            HeaderActions = connectionsPanel.Actions,
            Shown = () => connections.Show(),
        });
        tools.Add(new ToolWindow(ToolWindowIds.Structure, "Structure", IconKeys.Structure, ToolPlace.Side)
        {
            View = structureView,
            Shown = () => structure.Refresh(),
        });
        tools.Add(new ToolWindow(ToolWindowIds.History, "History", IconKeys.History, ToolPlace.Side)
        {
            View = historyView,
            Shown = () => history.Refresh(),
        });
        // Under the Explorer's stripe, as Passenger's (a theme's layout may say another place).
        tools.Add(new ToolWindow(ToolWindowIds.Bookmarks, BookmarksWords.Title, IconKeys.Bookmark, ToolPlace.Side)
        {
            Spot = ToolSpot.LeftBottom,
            Keys = Shortcuts.ShowBookmarks,
            View = bookmarksView,
            Shown = () => bookmarks.Refresh(),
        });
        tools.Add(new ToolWindow(ToolWindowIds.Find, "Find", IconKeys.Search, ToolPlace.Bottom)
        {
            View = resultsView,
            Hidden = () => Active?.Editor.Focus(),
        });
        tools.Add(new ToolWindow(ToolWindowIds.Problems, "Problems", IconKeys.Problems, ToolPlace.Bottom)
        {
            Keys = Shortcuts.Problems,
            View = problemsView,
            Shown = () => problems.Opened(),
            Hidden = () => Active?.Editor.Focus(),
        });
        tools.Add(new ToolWindow(ToolWindowIds.Terminal, "Terminal", IconKeys.Terminal, ToolPlace.Bottom)
        {
            Keys = Shortcuts.Terminal,
            View = Terminals,
            Shown = () => terminal.Opened(),
            Hidden = () => Active?.Editor.Focus(),
        });
        // Without what it does when it comes: the controllers it uses are not made yet.
        tools.Place(ToolWindowIds.Explorer, true);
    }
}
