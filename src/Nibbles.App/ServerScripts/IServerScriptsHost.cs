using Avalonia.Controls;

namespace Nibbles.App.ServerScripts;

/// <summary>What running a script on a server asks of the window around it.</summary>
internal interface IServerScriptsHost
{
    /// <summary>The window a dialog belongs to.</summary>
    Window Owner { get; }

    /// <summary>Says something in the status bar.</summary>
    void Say(string text);

    /// <summary>The arguments set for a script changed (or a script was renamed): the notice over the editor and the path bar's
    /// button are shown again.</summary>
    void ShowArgumentsNotice();
}
