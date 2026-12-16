using Avalonia.Controls;
using Nibbles.Core.Remote;
using Nibbles.Editor;

namespace Nibbles.App.ServerFiles;

/// <summary>What the server explorer asks of the window around it.</summary>
internal interface IServerFilesHost
{
    /// <summary>The window a dialog belongs to.</summary>
    Window Owner { get; }

    /// <summary>The editor's text size, which a new remote file's editor takes.</summary>
    double FontSize { get; }

    /// <summary>The tab in front.</summary>
    ITab? Front { get; }

    /// <summary>Puts a tab (a server's page, a remote file) in the tab bar and in front, adding it if it is not there.</summary>
    void Show(ITab tab);

    /// <summary>Hooks a new remote editor to the window: the editor's own hooks only (its menu, its caret, its zoom), never
    /// those of a file on this disk.</summary>
    void Configure(EditorTab tab);

    /// <summary>Puts words on the clipboard, remembered for Paste from History.</summary>
    void CopyText(string text);

    /// <summary>Logs in to a server in a terminal, as Connections does.</summary>
    void Connect(Connection connection);

    /// <summary>Says something in the status bar.</summary>
    void Say(string text);

    /// <summary>The session in front changed: the status bar item and the arrows are shown again.</summary>
    void ShowStatus();
}
