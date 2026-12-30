using Nibbles.App.PathBar;

namespace Nibbles.App.Shell;

/// <summary>The window as the path bar sees it (<see cref="IPathBarHost"/>).</summary>
internal sealed partial class MainWindow : IPathBarHost
{
    string? IPathBarHost.Folder => Folder;

    void IPathBarHost.FocusEditor() => Active?.Editor.Focus();
}
