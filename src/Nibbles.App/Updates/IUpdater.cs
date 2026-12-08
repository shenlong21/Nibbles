using Nibbles.Core.Updates;

namespace Nibbles.App.Updates;

/// <summary>What downloading an update came to.</summary>
internal abstract record UpdateOutcome
{
    /// <summary>Downloaded and checked, to install as Nibbles closes.</summary>
    public sealed record Ready : UpdateOutcome;

    /// <summary>The release carries nothing this copy installs, so it is only announced.</summary>
    public sealed record Unavailable : UpdateOutcome;

    /// <summary>Downloaded, but not what the release says it is.</summary>
    public sealed record Refused(string Why) : UpdateOutcome;

    /// <summary>Not downloaded: no network, a full disk.</summary>
    public sealed record Failed(string Why) : UpdateOutcome;
}

/// <summary>How the running copy replaces itself with a release. A copy that cannot (unpacked from an archive, built from
/// source, Linux) has none, and is only told of a newer one.</summary>
internal interface IUpdater
{
    Task<UpdateOutcome> DownloadAsync(Release release, Action<int> progress, CancellationToken cancel);

    /// <summary>Whether another window of this install is open, whose files an install would change under it.</summary>
    bool OtherWindowsOpen();

    /// <summary>Has the update made ready installed once this process has ended, and Nibbles started again if asked. False
    /// where the installer's own program could not be started.</summary>
    bool Install(bool restart);

    /// <summary>Removes what was downloaded, as turning update checks off asks.</summary>
    void Discard();
}
