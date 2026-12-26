using Avalonia.Controls;
using Nibbles.App.ServerScripts;
using Nibbles.Editor;
using Passenger.Core;

namespace Nibbles.App.Shell;

/// <summary>The window as running a script on a server sees it (<see cref="IServerScriptsHost"/>): where a run goes (a local
/// script to the terminal's own, a remote one to the server's terminal).</summary>
internal sealed partial class MainWindow : IServerScriptsHost
{
    private ServerScriptsController scripts = null!;

    /// <summary>Running scripts on servers, which the tests answer the questions of.</summary>
    internal ServerScriptsController ScriptWork => scripts;

    Window IServerScriptsHost.Owner => this;

    void IServerScriptsHost.Say(string text) => StatusBar.Said = text;

    /// <summary>Runs a tab's script: a file on a server on the server's terminal (the whole file, saved first; a selection is
    /// never run there), a local one in a terminal here, with its arguments.</summary>
    private void RunTab(EditorTab tab, string? selection)
    {
        if (tab.IsRemote)
        {
            UnawaitedWork.Observe(scripts.RunTabAsync(tab));
        }
        else
        {
            terminal.Run(tab, selection, scriptArguments.Of(tab));
        }
    }
}
