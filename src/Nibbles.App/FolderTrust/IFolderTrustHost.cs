using Avalonia.Controls;
using Nibbles.App.SourceControl;
using Nibbles.Core.SourceControl;
using Nibbles.Editor;

namespace Nibbles.App.FolderTrust;

/// <summary>What the question of trust asks of one window.</summary>
internal interface IFolderTrustHost
{
    /// <summary>The window the question is shown over.</summary>
    Window Owner { get; }

    /// <summary>The open folder; null with none.</summary>
    string? Folder { get; }

    /// <summary>Whether it is the window in front.</summary>
    bool IsInFront { get; }

    /// <summary>Where Git is looked for.</summary>
    GitLimits GitLimits { get; }

    /// <summary>The editor tabs on files of this computer.</summary>
    IEnumerable<EditorTab> Editors { get; }

    /// <summary>The Git job under way in it (a commit, a push, any change), with its repository; null while there is
    /// none.</summary>
    GitJob? GitAtWork { get; }

    /// <summary>Starts a tab's language server again.</summary>
    void RestartServer(EditorTab tab);

    /// <summary>An answer was given or taken back, or the switch was turned: what runs only under trust is looked at
    /// again.</summary>
    void TrustChanged();

    /// <summary>Whether the folder it has open is trusted, as last read from the disk.</summary>
    void FolderStands(string folder, bool trusted);

    /// <summary>Whether a notice that a server waits may be shown has changed.</summary>
    void ShowTrustNotice();

    /// <summary>Tells something that stays until it is dismissed.</summary>
    void ShowNotice(string words);
}
