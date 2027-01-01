using Avalonia.Controls;
using Nibbles.App.FolderTrust;
using Nibbles.App.SourceControl;
using Nibbles.Core.SourceControl;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as the question of trust sees it (<see cref="IFolderTrustHost"/>).</summary>
internal sealed partial class MainWindow : IFolderTrustHost
{
    /// <summary>The folder last looked at for trust, and what was found; null before the first look.</summary>
    private (string Folder, bool Trusted)? standsAs;

    /// <summary>Whether the open folder is known not to be trusted, which Trust Folder… shows for.</summary>
    internal bool FolderUntrusted => standsAs is { Trusted: false } stands && stands.Folder == Folder;

    /// <summary>Asks about the open folder, or about what a tab's server waits for, because the person wants to.</summary>
    private Task<bool> AskTrustAsync(EditorTab? tab = null) => owner.FolderTrust.AskAsync(this, tab?.Path);

    private void StartFolderTrust()
    {
        owner.FolderTrust.Add(this);
        // Not at once: a window is not yet in front, nor shown, as these are raised.
        Opened += (_, _) => FolderTrustController.Later(owner.FolderTrust.Pump);
        Activated += (_, _) => FolderTrustController.Later(owner.FolderTrust.Pump);
        Closed += (_, _) => owner.FolderTrust.Remove(this);
    }

    Window IFolderTrustHost.Owner => this;

    string? IFolderTrustHost.Folder => Folder;

    bool IFolderTrustHost.IsInFront => owner.IsFront(this);

    GitLimits IFolderTrustHost.GitLimits => scm.Limits;

    IEnumerable<EditorTab> IFolderTrustHost.Editors => LocalTabs.OfType<EditorTab>();

    GitJob? IFolderTrustHost.GitAtWork => scm.Working;

    void IFolderTrustHost.RestartServer(EditorTab tab) => languageServers.Restart(tab);

    void IFolderTrustHost.FolderStands(string folder, bool trusted) => standsAs = (folder, trusted);

    void IFolderTrustHost.ShowTrustNotice() => ShowProblem();

    void IFolderTrustHost.TrustChanged()
    {
        scm.Read();
        languageServers.RestartUntrusted();
    }
}
