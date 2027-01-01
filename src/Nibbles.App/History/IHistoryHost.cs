using Nibbles.Core.Preferences;
using Nibbles.Core.SourceControl;
using Nibbles.Editor;
using Nibbles.App.SourceControl;

namespace Nibbles.App.History;

/// <summary>What Local History asks of the window around it.</summary>
internal interface IHistoryHost
{
    /// <summary>The editor in front, if any.</summary>
    EditorTab? Current { get; }

    /// <summary>What the settings say an editor looks like, which a comparison's text takes.</summary>
    EditorLook Look { get; }

    /// <summary>The open tabs.</summary>
    IEnumerable<ITab> OpenTabs { get; }

    /// <summary>Puts a tab in front, adding it first if it is not open.</summary>
    void Show(ITab tab);

    /// <summary>Opens a file and answers its editor, or null where it cannot be opened.</summary>
    EditorTab? Open(string path);

    /// <summary>The folder's repository, or null where there is none.</summary>
    Git? Repository { get; }

    /// <summary>Why the folder's repository could not be read in time, or null.</summary>
    string? GitUnread { get; }

    /// <summary>Set while the folder's repository waits for trust, else null.</summary>
    GitWaits? GitWaits { get; }

    /// <summary>Asks whether the open folder is trusted.</summary>
    void TrustFolder();

    /// <summary>Reads the repository again.</summary>
    void RetryGit();

    /// <summary>Opens what a commit changed in a file.</summary>
    void ShowCommit(GitCommit commit);

    void CopyText(string text);

    /// <summary>Opens Settings at a page and row.</summary>
    void ShowSettings(string page, Setting<Settings> row);

    /// <summary>Says something in the status bar.</summary>
    void Say(string text);
}
