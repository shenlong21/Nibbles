using Avalonia.Controls;
using Nibbles.App.Results;
using Nibbles.App.Shell;
using Nibbles.Core.Trust;
using Nibbles.Editor;

namespace Nibbles.App.LanguageServers;

/// <summary>What the language servers ask of the window around them.</summary>
internal interface ILanguageServersHost
{
    /// <summary>The window a dialog belongs to.</summary>
    Window Owner { get; }

    /// <summary>The open folder, which a server is started for; null with none, when it is given no root.</summary>
    string? Folder { get; }

    /// <summary>Which folders a server may be started for.</summary>
    TrustedFolders Trust { get; }

    /// <summary>A tab's server waits for trust, which may be asked for.</summary>
    void AskTrust(EditorTab tab);

    /// <summary>Whether a tab's server waits for trust with no question about it on show or to come.</summary>
    bool WaitsUnasked(EditorTab tab);

    /// <summary>Asks about what a tab's server waits for, because the person wants to.</summary>
    void TrustFor(EditorTab tab);

    /// <summary>The editor tab in front, if one is.</summary>
    EditorTab? ActiveEditor { get; }

    /// <summary>Every open tab.</summary>
    IEnumerable<ITab> OpenTabs { get; }

    void OpenFile(string path);

    /// <summary>Shows a list to pick from, narrowed by typing, under the title.</summary>
    void Choose(string title, string placeholder, IReadOnlyList<Choice> choices);

    /// <summary>Shows a popup over the window, under the active editor's caret where it can be told.</summary>
    void ShowPopup(PopupBox popup);

    /// <summary>Closes the popup, the keys going back where they were.</summary>
    void ClosePopup();

    /// <summary>Opens a file with a stretch of it chosen, a jump that Back returns from.</summary>
    void OpenAt(string path, int line, int column, int length);

    /// <summary>Keeps what was found in the Find window, and shows it.</summary>
    void Keep(Found found);

    /// <summary>Does a jump that Back returns from.</summary>
    void Jump(Action go);

    /// <summary>Says something in the status bar.</summary>
    void Say(string text);

    /// <summary>Shows the active editor's problem again: a server installed may have ended it.</summary>
    void ShowProblem();
}
