using Nibbles.App.FolderTrust;

namespace Nibbles.App.SourceControl;

/// <summary>A repository that waits for its folder's trust, and whether there is a Git to run once it has it.</summary>
internal sealed record GitWaits(bool Installed)
{
    public string Why => Installed ? FolderTrustWords.GitWaits : FolderTrustWords.GitMissing;
}
