using Nibbles.Core.Files;
using Nibbles.Core.Remote;

namespace Nibbles.Core.Transfers;

/// <summary>This computer's disk as one end of a transfer. Bytes are written through <see cref="AtomicFile"/> alone, so a
/// download that is stopped leaves nothing half-written; a name this computer cannot hold fails that file, saying so.</summary>
public sealed class LocalSide : ITransferSide
{
    private static readonly string[] ReservedNames =
    [
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    ];

    private const string WindowsRefuses = "<>:\"|?*\\/";

    /// <summary>Joined, never replaced: <c>Path.Combine</c> would take a name like <c>a:b</c> for a rooted path on Windows.</summary>
    public string Combine(string folder, string name) => Path.Join(folder, name);

    /// <summary>The last name, cut at a separator alone (a colon in a name is not a drive).</summary>
    public string NameOf(string path)
    {
        string whole = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return whole[(whole.LastIndexOfAny([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar]) + 1)..];
    }

    /// <summary>Null where this computer can hold a file of that name; otherwise why not (on Windows: <c>&lt;&gt;:"|?*</c>, a
    /// trailing dot or space, a device's name such as <c>CON</c>).</summary>
    public static string? CheckName(string name)
    {
        if (name.Length == 0 || name.Contains('\0') || name is "." or "..")
        {
            return $"\"{name}\" cannot be a name on this computer.";
        }
        if (!OperatingSystem.IsWindows())
        {
            return name.Contains('/') ? "A name cannot hold a slash." : null;
        }
        if (name.Any(letter => letter < ' ' || WindowsRefuses.Contains(letter)))
        {
            return $"{name}: Windows does not allow any of < > : \" | ? * \\ / in a name.";
        }
        if (name.EndsWith('.') || name.EndsWith(' '))
        {
            return $"{name}: Windows does not allow a name to end in a dot or a space.";
        }
        string stem = name.Split('.')[0].TrimEnd(' ');
        return ReservedNames.Contains(stem, StringComparer.OrdinalIgnoreCase) ? $"{name}: {stem} is a name Windows keeps for a device." : null;
    }

    public Task<IReadOnlyList<SideEntry>> ListAsync(string folder, CancellationToken cancel)
    {
        List<SideEntry> entries = [];
        foreach (FileSystemInfo info in new DirectoryInfo(folder).EnumerateFileSystemInfos())
        {
            cancel.ThrowIfCancellationRequested();
            if (Describe(info) is { } entry)
            {
                entries.Add(entry);
            }
        }
        return Task.FromResult<IReadOnlyList<SideEntry>>([.. entries.OrderBy(entry => entry.Name, StringComparer.Ordinal)]);
    }

    public Task<SideEntry?> LookAsync(string path, CancellationToken cancel)
    {
        FileSystemInfo info = Directory.Exists(path) ? new DirectoryInfo(path) : new FileInfo(path);
        return Task.FromResult(Describe(info));
    }

    public Task MakeFolderAsync(string path, CancellationToken cancel)
    {
        if (CheckName(NameOf(path)) is { } why)
        {
            throw new SideFailure(why);
        }
        Directory.CreateDirectory(path);
        return Task.CompletedTask;
    }

    public Task<Stream> OpenReadAsync(string path, CancellationToken cancel) =>
        Task.FromResult<Stream>(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete,
            RemoteLimits.TransferPiece, FileOptions.Asynchronous | FileOptions.SequentialScan));

    public async Task WriteAsync(string path, Stream source, bool replace, IProgress<long>? progress, CancellationToken cancel)
    {
        if (CheckName(NameOf(path)) is { } why)
        {
            throw new SideFailure(why);
        }
        try
        {
            await AtomicFile.WriteAsync(path, (stream, token) => Pump.CopyAsync(source, stream, progress, token), replace, cancel);
        }
        catch (IOException) when (!replace && File.Exists(path))
        {
            throw new SideFailure($"{NameOf(path)} is there already.", exists: true);
        }
    }

    /// <summary>A file, a folder, or a link told apart as a transfer needs: a link to a file is the file it leads to, a link to a
    /// folder or to nothing is skipped, saying so. Null where nothing is there.</summary>
    private static SideEntry? Describe(FileSystemInfo info)
    {
        if (info.LinkTarget is not null)
        {
            FileSystemInfo? end;
            try
            {
                end = info.ResolveLinkTarget(returnFinalTarget: true);
            }
            catch (IOException)
            {
                end = null;
            }
            if (end is null || !(Directory.Exists(end.FullName) || File.Exists(end.FullName)))
            {
                return new SideEntry(info.Name, info.FullName, SideKind.Skipped, 0, info.LastWriteTime, "a link that leads nowhere");
            }
            if (Directory.Exists(end.FullName))
            {
                return new SideEntry(info.Name, info.FullName, SideKind.Skipped, 0, end.LastWriteTime, "a link to a folder is not followed");
            }
            FileInfo file = new(end.FullName);
            return new SideEntry(info.Name, info.FullName, SideKind.File, file.Length, file.LastWriteTime);
        }
        if (info is DirectoryInfo { Exists: true } folder)
        {
            return new SideEntry(folder.Name, folder.FullName, SideKind.Folder, 0, folder.LastWriteTime);
        }
        return info is FileInfo { Exists: true } found
            ? new SideEntry(found.Name, found.FullName, SideKind.File, found.Length, found.LastWriteTime)
            : null;
    }
}

/// <summary>Copies a stream in the pieces a transfer is made of.</summary>
internal static class Pump
{
    public static async Task CopyAsync(Stream from, Stream to, IProgress<long>? progress, CancellationToken cancel)
    {
        byte[] buffer = new byte[RemoteLimits.TransferPiece];
        int count;
        while ((count = await from.ReadAsync(buffer, cancel)) > 0)
        {
            await to.WriteAsync(buffer.AsMemory(0, count), cancel);
            progress?.Report(count);
        }
    }
}
