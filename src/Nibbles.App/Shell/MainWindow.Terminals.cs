using Nibbles.App.Docking;
using Nibbles.App.Terminals;
using Nibbles.Core.Scripts;
using Nibbles.Terminal;

namespace Nibbles.App.Shell;

/// <summary>The window as the terminals see it (<see cref="ITerminalsHost"/>).</summary>
internal sealed partial class MainWindow : ITerminalsHost
{
    TerminalLook ITerminalsHost.Look => new(settings.TerminalFontSize ?? settings.EditorSize,
        Enum.TryParse(settings.TerminalCursor, out CursorShape cursor) ? cursor : CursorShape.Block, settings.TerminalCopyOnSelection);

    ShellType ITerminalsHost.Shell => Enum.TryParse(settings.TerminalShell, out ShellType shell) ? shell : ShellType.PowerShell;

    IEnumerable<ITab> ITerminalsHost.OpenTabs => tabBar.All;

    /// <summary>The window's terminals, which the tests read.</summary>
    internal TerminalsController TerminalWork => terminal;

    void ITerminalsHost.Activate(ITab tab) => tabBar.Show(tab);

    bool ITerminalsHost.PanelShown => tools.IsShown(ToolWindowIds.Terminal);

    void ITerminalsHost.ShowPanel() => tools.Place(ToolWindowIds.Terminal, true);

    void ITerminalsHost.TogglePanel() => tools.Toggle(ToolWindowIds.Terminal);

    void ITerminalsHost.FocusEditor() => Active?.Editor.Focus();

    void ITerminalsHost.Say(string text) => StatusBar.Said = text;

    void ITerminalsHost.Try(Action work) => Try(work);
}
