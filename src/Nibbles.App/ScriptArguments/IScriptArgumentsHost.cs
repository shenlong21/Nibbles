using Avalonia.Controls;
using Nibbles.Editor;

namespace Nibbles.App.ScriptArguments;

/// <summary>What scripts' arguments ask of the window around them.</summary>
internal interface IScriptArgumentsHost
{
    /// <summary>The window a dialog belongs to, whose closing ends what is listened to.</summary>
    Window Owner { get; }

    /// <summary>The script on a server that a tab of a server's file is; null where it is none.</summary>
    ScriptTarget? ServerTarget(EditorTab tab);

    /// <summary>What is kept, or whether the feature is on, changed: the notice over the editor and the path bar's button are
    /// shown again.</summary>
    void ShowArgumentsNotice();
}
