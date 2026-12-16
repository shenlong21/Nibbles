namespace Nibbles.Core.Remote;

/// <summary>What an entry in a folder on the server is.</summary>
public enum RemoteKind
{
    File,
    Folder,

    /// <summary>A symbolic link. SSH.NET cannot read where it leads, only whether it leads to a folder
    /// (<see cref="RemoteEntry.LeadsToFolder"/>).</summary>
    Link,
}

/// <summary>One entry of a listing, or one file looked at, as SFTP tells it.</summary>
/// <param name="Name">Its name in its folder.</param>
/// <param name="FullPath">Its whole path on the server.</param>
/// <param name="Kind">A file, a folder or a link.</param>
/// <param name="Mode">The permission bits with setuid (04000), setgid (02000) and sticky (01000): what chmod takes, no type.</param>
/// <param name="Uid">The owner's number: SFTP gives no names.</param>
/// <param name="Gid">The group's number.</param>
/// <param name="Size">Its length in bytes.</param>
/// <param name="Modified">When it was last written, as the server's clock tells, in the offset it is to be read in.</param>
/// <param name="LeadsToFolder">For a link: whether stat, which follows it, says it is a folder.</param>
public sealed record RemoteEntry(
    string Name,
    string FullPath,
    RemoteKind Kind,
    int Mode,
    uint Uid,
    uint Gid,
    long Size,
    DateTimeOffset Modified,
    bool LeadsToFolder = false)
{
    public const int SetUid = 0x800;
    public const int SetGid = 0x400;
    public const int Sticky = 0x200;

    /// <summary>All the bits chmod sets: the permissions and the three special ones.</summary>
    public const int ModeBits = 0xFFF;

    /// <summary>A folder, or a link to one: what Enter lists.</summary>
    public bool OpensAsFolder => Kind == RemoteKind.Folder || (Kind == RemoteKind.Link && LeadsToFolder);
}
