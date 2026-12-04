using Avalonia.Controls;
using Nibbles.App.Connections;

namespace Nibbles.App;

/// <summary>The window as the connections see it (<see cref="IConnectionsHost"/>).</summary>
internal sealed partial class MainWindow : IConnectionsHost
{
    string IConnectionsHost.Folder => root.Path;

    Window IConnectionsHost.Owner => this;

    void IConnectionsHost.Say(string text) => PathStatus.Text = text;
}
