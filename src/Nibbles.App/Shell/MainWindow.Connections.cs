using Nibbles.App.Preferences;
using Avalonia.Controls;
using Nibbles.App.Connections;

namespace Nibbles.App.Shell;

/// <summary>The window as the connections see it (<see cref="IConnectionsHost"/>).</summary>
internal sealed partial class MainWindow : IConnectionsHost
{
    /// <summary>The window's connections, which the tests read.</summary>
    internal ConnectionsController ConnectionWork => connections;

    string? IConnectionsHost.Folder => Folder;

    Window IConnectionsHost.Owner => this;

    bool IConnectionsHost.PlainSecretsAllowed
    {
        get => settings.PlainSecrets;
        set
        {
            settings.Change(Declared.PlainSecrets, value);
        }
    }

    string? IConnectionsHost.ConnectionsFixed => owner.KeptNothing;

    void IConnectionsHost.Say(string text) => StatusBar.Said = text;
}
