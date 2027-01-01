namespace Nibbles.Core.Trust;

/// <summary>Leave to start programs for one folder. Only <see cref="TrustedFolders"/> makes one, so whatever asks for a
/// grant cannot be reached without having asked whether the folder is trusted.</summary>
public sealed class TrustGrant
{
    private readonly CancellationTokenSource ended = new();

    /// <param name="seal">What only <see cref="TrustedFolders"/> holds; the constructor refuses any other.</param>
    /// <param name="folder">The folder it is for.</param>
    /// <param name="top">The top of its repository, if it is in one.</param>
    internal TrustGrant(object seal, string folder, string? top)
    {
        TrustedFolders.MustBeSeal(seal);
        Folder = folder;
        Top = top;
    }

    /// <summary>The real path of the folder it is for.</summary>
    public string Folder { get; }

    /// <summary>The top of the repository the folder is in; null where it is in none, and Git has nothing to work
    /// on.</summary>
    public string? Top { get; }

    /// <summary>Cancelled as soon as the folder's trust goes: what was started under the grant ends then, and nothing more
    /// is started.</summary>
    public CancellationToken Ended => ended.Token;

    internal void End() => ended.Cancel();
}
