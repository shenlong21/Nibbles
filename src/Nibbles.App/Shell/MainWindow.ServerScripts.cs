using Avalonia.Controls;
using Nibbles.App.ServerScripts;
using Nibbles.Editor;
using Passenger.Core;

namespace Nibbles.App.Shell;

/// <summary>The window as running a script on a server sees it (<see cref="IServerScriptsHost"/>): where a run goes (a local
/// script to the terminal's own, a remote one to the server's terminal), and the arguments' button over the editor.</summary>
internal sealed partial class MainWindow : IServerScriptsHost
{
    private ServerScriptsController scripts = null!;

    /// <summary>Running scripts on servers, which the tests answer the questions of.</summary>
    internal ServerScriptsController ScriptWork => scripts;

    Window IServerScriptsHost.Owner => this;

    void IServerScriptsHost.Say(string text) => StatusBar.Said = text;

    void IServerScriptsHost.ShowArgumentsNotice()
    {
        ShowProblem();
        ShowArgumentsButton();
    }

    private void StartServerScripts()
    {
        ActionButtons.Give(ArgumentsButton, IconKeys.Arguments, actions.SetScriptArguments);
        ShowArgumentsButton();
    }

    /// <summary>Runs a tab's script: a file on a server on the server's terminal (the whole file, saved first; a selection is
    /// never run there), a local one in a terminal here.</summary>
    private void RunTab(EditorTab tab, string? selection)
    {
        if (tab.IsRemote)
        {
            UnawaitedWork.Observe(scripts.RunTabAsync(tab));
        }
        else
        {
            terminal.Run(tab, selection);
        }
    }

    /// <summary>The arguments' button at the right of the path bar shows while the tab in front is a script on a server.</summary>
    private void ShowArgumentsButton() => ArgumentsButton.IsVisible = actions.SetScriptArguments.Can();
}
