using Nibbles.App.Connections;
using Nibbles.App.Docking;
using Nibbles.App.Explorer;
using Nibbles.App.Problems;
using Nibbles.App.SourceControl;

namespace Nibbles.App.Shell;

/// <summary>The window's tool windows, each declared once: the <see cref="ToolHost"/> makes their stripe buttons, their
/// pane's header and their switching from these.</summary>
internal sealed partial class MainWindow
{
    private readonly ExplorerView explorerView = new();
    private readonly GitPanel gitPanel = new();
    private readonly ConnectionsPanel connectionsPanel = new();
    private readonly ProblemsView problemsView = new();
    private ToolHost tools = null!;

    private void StartToolWindows()
    {
        tools = new ToolHost(Stripe, SidePanel, Body.ColumnDefinitions[1], Splitter, BottomPanel, BottomSplitter, Work.RowDefinitions[1],
            Work.RowDefinitions[2]);
        tools.Add(new ToolWindow(ToolWindowIds.Explorer, "Explorer", IconKeys.Explorer, ToolPlace.Side)
        {
            Keys = Shortcuts.Explorer,
            View = explorerView,
        });
        tools.Add(new ToolWindow(ToolWindowIds.Git, "Source Control", IconKeys.Branch, ToolPlace.Side)
        {
            Keys = Shortcuts.Git,
            View = gitPanel,
            HeaderActions = gitPanel.Actions,
            Shown = () => scm.Read(),
        });
        tools.Add(new ToolWindow(ToolWindowIds.Connections, "Connections", IconKeys.Server, ToolPlace.Side)
        {
            View = connectionsPanel,
            HeaderActions = connectionsPanel.Actions,
            Shown = () => connections.Show(),
        });
        tools.Add(new ToolWindow(ToolWindowIds.Problems, "Problems", IconKeys.Problems, ToolPlace.Bottom)
        {
            Keys = Shortcuts.Problems,
            View = problemsView,
            Shown = () => problems.Opened(),
            Hidden = () => Active?.Editor.TextArea.Focus(),
        });
        tools.Add(new ToolWindow(ToolWindowIds.Terminal, "Terminal", IconKeys.Terminal, ToolPlace.Bottom)
        {
            Keys = Shortcuts.Terminal,
            View = Terminals,
            Shown = () => terminal.Opened(),
            Hidden = () => Active?.Editor.TextArea.Focus(),
        });
        tools.Show(ToolWindowIds.Explorer);
    }
}
