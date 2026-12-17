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

    /// <summary>Asks a name in the Explorer's dialog (the title, the name to begin with); null where the person gave up.</summary>
    Task<string?> AskNameAsync(string title, string current);

    /// <summary>Asks whether to delete, <paramref name="question"/> being what goes and that it cannot be undone and
    /// <paramref name="affected"/> the rows listed under it.</summary>
    Task<bool> ConfirmDeleteAsync(string question, IReadOnlyList<string> affected);

    /// <summary>Asks files of this computer through the system's picker (the title); none where the person gave up.</summary>
    Task<IReadOnlyList<string>> PickFilesAsync(string title);

    /// <summary>Asks a folder of this computer through the system's picker; null where the person gave up.</summary>
    Task<string?> PickFolderAsync(string title);

    /// <summary>Says something that is only to be read, in a dialog (the title, the words).</summary>
    Task TellAsync(string title, string message);

    /// <summary>Shows the transfer that is running in the status bar, or takes it away (null).</summary>
    void ShowJob(JobStatus? job);

    /// <summary>Closes a remote file's tab, as its cross does.</summary>
    void Close(EditorTab tab);

    /// <summary>Logs in to a server in a terminal, as Connections does.</summary>
    void Connect(Connection connection);

    /// <summary>Says something in the status bar.</summary>
    void Say(string text);

    /// <summary>The session in front changed: the status bar item and the arrows are shown again.</summary>
    void ShowStatus();
}
