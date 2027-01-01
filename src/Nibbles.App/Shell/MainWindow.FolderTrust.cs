using Avalonia.Controls;
using Nibbles.App.FolderTrust;
using Nibbles.Core.SourceControl;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as the question of trust sees it (<see cref="IFolderTrustHost"/>).</summary>
internal sealed partial class MainWindow : IFolderTrustHost
{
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

    void IFolderTrustHost.RestartServer(EditorTab tab) => languageServers.Restart(tab);

    void IFolderTrustHost.TrustChanged()
    {
        scm.Read();
        languageServers.RestartUntrusted();
    }
}
