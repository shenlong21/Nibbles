namespace Nibbles.Core.Remote;

/// <summary>What is too much to take over a link. A local file has no limit; a remote one is read into memory, so it has.</summary>
public static class RemoteLimits
{
    /// <summary>The longest file opened from a server: 10 MB, checked from its size before anything is read.</summary>
    public const long LargestFile = 10 * 1024 * 1024;

    /// <summary>The size of one piece of a transfer: 256 KiB, one round trip on the session.</summary>
    public const int TransferPiece = 256 * 1024;
}

/// <summary>How long the links wait or repeat.</summary>
public static class RemoteTiming
{
    /// <summary>How often an open session makes itself heard, so an idle page is not dropped by the server or a firewall.</summary>
    public static readonly TimeSpan KeepAlive = TimeSpan.FromSeconds(30);
}
