namespace Nibbles.Core.Transfers;

/// <summary>One end of a transfer: this computer's disk, or a server. A transfer reads from one side and writes to the other
/// through this, and knows nothing of either. Failures leave as <see cref="SideFailure"/>, <c>RemoteFailure</c>, or the disk's
/// <see cref="IOException"/> and <see cref="UnauthorizedAccessException"/>; a stop is <see cref="OperationCanceledException"/>.</summary>
public interface ITransferSide
{
    /// <summary>A name in a folder, by this side's own rules.</summary>
    string Combine(string folder, string name);

    /// <summary>The last name of a path.</summary>
    string NameOf(string path);

    /// <summary>What a folder holds, by name, folders and files; a link to a file is a file, a link to a folder is skipped.</summary>
    Task<IReadOnlyList<SideEntry>> ListAsync(string folder, CancellationToken cancel);

    /// <summary>What a path is, or null where there is nothing.</summary>
    Task<SideEntry?> LookAsync(string path, CancellationToken cancel);

    /// <summary>Makes a folder (its parent is there).</summary>
    Task MakeFolderAsync(string path, CancellationToken cancel);

    /// <summary>A file's bytes as a stream to read through, in pieces; the caller disposes it.</summary>
    Task<Stream> OpenReadAsync(string path, CancellationToken cancel);

    /// <summary>Writes a file from <paramref name="source"/>, whole or not at all: beside its place first, then swapped in.
    /// Where <paramref name="replace"/> is false a file that is there, or that appears meanwhile, is never taken the place of
    /// (<see cref="SideFailure.Exists"/>). Where it is true a file that cannot be replaced as it was fails, saying why.
    /// <paramref name="progress"/> is told the bytes of each piece.</summary>
    Task WriteAsync(string path, Stream source, bool replace, IProgress<long>? progress, CancellationToken cancel);
}
