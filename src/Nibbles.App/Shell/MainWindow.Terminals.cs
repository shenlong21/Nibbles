using Nibbles.App.Docking;
using Nibbles.App.Terminals;

namespace Nibbles.App.Shell;

/// <summary>The window as the terminals see it (<see cref="ITerminalsHost"/>).</summary>
internal sealed partial class MainWindow : ITerminalsHost
{
    double ITerminalsHost.FontSize => settings.FontSize;

    IEnumerable<ITab> ITerminalsHost.OpenTabs => tabBar.All;

    void ITerminalsHost.ShowPanel() => tools.Place(ToolWindowIds.Terminal, true);

    void ITerminalsHost.TogglePanel() => tools.Toggle(ToolWindowIds.Terminal);

    void ITerminalsHost.FocusEditor() => Active?.Editor.TextArea.Focus();

    void ITerminalsHost.Try(Action work) => Try(work);
}
