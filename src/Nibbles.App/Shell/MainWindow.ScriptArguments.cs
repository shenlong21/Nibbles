using Avalonia.Controls;
using Nibbles.App.ScriptArguments;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as scripts' arguments see it (<see cref="IScriptArgumentsHost"/>): a server's script is the one that
/// runs them, and the button and notice over the editor.</summary>
internal sealed partial class MainWindow : IScriptArgumentsHost
{
    private ScriptArgumentsController scriptArguments = null!;

    /// <summary>The scripts' arguments, whose dialog the tests answer.</summary>
    internal ScriptArgumentsController ArgumentWork => scriptArguments;

    Window IScriptArgumentsHost.Owner => this;

    ScriptTarget? IScriptArgumentsHost.ServerTarget(EditorTab tab) => scripts.TargetOf(tab);

    void IScriptArgumentsHost.ShowArgumentsNotice()
    {
        ShowProblem();
        ShowArgumentsButton();
    }

    private void StartScriptArguments() =>
        ActionButtons.Give(ArgumentsButton, IconKeys.Arguments, actions.SetScriptArguments, whileItCan: true);

    /// <summary>The arguments' button at the right of the path bar shows while the tab in front is a script.</summary>
    private void ShowArgumentsButton() => ActionButtons.ShowWhileItCan(ArgumentsButton, actions.SetScriptArguments);
}
