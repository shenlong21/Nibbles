using Avalonia.Controls;
using Nibbles.App.Explorer;
using Nibbles.App.Editors;

namespace Nibbles.App.Shell;

/// <summary>The window as the explorer sees it (<see cref="IExplorerHost"/>).</summary>
internal sealed partial class MainWindow : IExplorerHost
{
    Window IExplorerHost.Owner => this;

    EditorTab? IExplorerHost.ActiveEditor => Active;

    IEnumerable<ITab> IExplorerHost.OpenTabs => tabBar.All;

    void IExplorerHost.OpenFile(string path) => OpenFile(path);

    void IExplorerHost.CloseEditor(EditorTab tab) => tabBar.Remove(tab);

    bool IExplorerHost.CanLeave() => tabBar.CanLeave();

    void IExplorerHost.Try(Action work) => Try(work);
}
