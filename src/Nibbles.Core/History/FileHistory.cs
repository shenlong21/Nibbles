using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Nibbles.Core.Files;

namespace Nibbles.Core.History;

/// <summary>What made a version of a file: it was first opened, saved here, changed by another program, restored from an
/// earlier version, replaced in by Find in Files, or about to be discarded.</summary>
public enum VersionKind
{
    Opened,
    Saved,
    ChangedOutside,
    Restored,
    Replaced,
    Discarded,
}

/// <summary>A version of a file that was kept: when, what made it, and which content it holds.</summary>
public sealed record FileVersion(DateTimeOffset Time, VersionKind Kind, string Hash);

/// <summary>Local History: the versions Nibbles has seen of each file, whether or not Git has them. A folder per file under
/// <paramref name="root"/> holds the list and each content once, compressed. Saves that follow one another within a minute
/// count as one version, and a file keeps its newest <see cref="Most"/> of the last <see cref="Days"/> days. Keeping history
/// never gets in the way of what is being done: what cannot be written is let go. A list that cannot be read (held by another
/// program, damaged, or away while copies are there) is never taken for an empty one: nothing of that file's history is written or removed.</summary>
public sealed class FileHistory(string root, Func<DateTimeOffset>? clock = null)
{
    public const int Most = 100;
    public const int Days = 30;

    /// <summary>A text longer than this is not kept.</summary>
    public const int Longest = 2 * 1024 * 1024;

    private const string ListName = "versions.json";

    private static readonly TimeSpan Together = TimeSpan.FromMinutes(1);

    /// <summary>Copies whose list has been away longer than this have lost it: no window is swapping it in.</summary>
    private static readonly TimeSpan ListAway = TimeSpan.FromMinutes(1);

    private readonly Func<DateTimeOffset> now = clock ?? (() => DateTimeOffset.Now);

    private sealed record Kept(string File, List<FileVersion> Versions);

    /// <summary>Raised with a file's path when its versions change.</summary>
    public event Action<string>? Changed;

    /// <summary>Keeps a file's text as a version, unless it is what the newest one holds. One opened that differs from what
    /// was kept was changed by another program.</summary>
    public void Keep(string path, string text, VersionKind kind)
    {
        if (text.Length > Longest)
        {
            return;
        }
        try
        {
            string folder = FolderOf(path);
            List<FileVersion> versions = Listed(folder, wait: true);
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            string hash = Hash(bytes);
            if (versions.Count > 0 && versions[^1].Hash == hash)
            {
                return;
            }
            if (kind == VersionKind.Opened && versions.Count > 0)
            {
                kind = VersionKind.ChangedOutside;
            }
            DateTimeOffset time = now();
            FileVersion version = new(time, kind, hash);
            if (kind == VersionKind.Saved && versions.Count > 0 && versions[^1].Kind == VersionKind.Saved
                && time - versions[^1].Time < Together)
            {
                // The burst keeps the time it began, so that typing on and on still leaves a version a minute.
                version = version with { Time = versions[^1].Time };
                versions.RemoveAt(versions.Count - 1);
            }
            if (versions.Count == 0 || versions[^1].Hash != hash)
            {
                versions.Add(version);
            }
            // A copy of a file is as private as the file may be (a key, a password file): its owner's alone, off Windows.
            if (OperatingSystem.IsWindows())
            {
                Directory.CreateDirectory(folder);
            }
            else
            {
                Directory.CreateDirectory(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
            string blob = BlobOf(folder, hash);
            if (!File.Exists(blob))
            {
                AtomicFile.Write(blob, Squeeze(bytes), ownerOnly: true);
            }
            // The newest stays however old it is.
            DateTimeOffset oldest = time.AddDays(-Days);
            versions = [.. versions.Where((each, i) => i == versions.Count - 1 || each.Time >= oldest).TakeLast(Most)];
            AtomicFile.Write(Path.Combine(folder, ListName),
                Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new Kept(Path.GetFullPath(path), versions))), ownerOnly: true);
            HashSet<string> held = [.. versions.Select(each => BlobOf(folder, each.Hash))];
            foreach (string stale in Directory.EnumerateFiles(folder, "*.gz").Where(file => !held.Contains(file)).ToList())
            {
                File.Delete(stale);
            }
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or JsonException)
        {
            return;
        }
        Changed?.Invoke(path);
    }

    /// <summary>A file's versions, the newest first; none where they cannot be read. It is asked as the window is drawn, so it
    /// never waits: the next look will do.</summary>
    public IReadOnlyList<FileVersion> Of(string path)
    {
        try
        {
            List<FileVersion> versions = Listed(FolderOf(path), wait: false);
            versions.Reverse();
            return versions;
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    /// <summary>The text a version holds, or null where it cannot be read any more.</summary>
    public string? Read(string path, FileVersion version)
    {
        try
        {
            using FileStream file = File.OpenRead(BlobOf(FolderOf(path), version.Hash));
            using GZipStream unsqueezed = new(file, CompressionMode.Decompress);
            using StreamReader reader = new(unsqueezed, Encoding.UTF8, detectEncodingFromByteOrderMarks: false);
            return reader.ReadToEnd();
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return null;
        }
    }

    /// <summary>Forgets the files nothing was kept of for <see cref="Days"/> days.</summary>
    public void Prune()
    {
        try
        {
            if (!Directory.Exists(root))
            {
                return;
            }
            DateTime oldest = now().UtcDateTime.AddDays(-Days);
            foreach (string folder in Directory.EnumerateDirectories(root).ToList())
            {
                string list = Path.Combine(folder, ListName);
                bool forgotten = File.Exists(list)
                    ? File.GetLastWriteTimeUtc(list) < oldest
                    : Directory.GetLastWriteTimeUtc(folder) < now().UtcDateTime - ListAway;
                if (forgotten)
                {
                    // The list first: where it is held nothing goes, rather than the copies it names.
                    File.Delete(list);
                    Directory.Delete(folder, recursive: true);
                }
            }
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // Another window may be writing there: the next start tries again.
        }
    }

    private static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private string FolderOf(string path) => Path.Combine(root, Hash(Encoding.UTF8.GetBytes(Paths.Key(path)))[..32]);

    private static string BlobOf(string folder, string hash) => Path.Combine(folder, hash + ".gz");

    /// <summary>The versions listed in a file's folder, the oldest first: none only where nothing is kept.</summary>
    /// <param name="folder">The file's folder.</param>
    /// <param name="wait">Waits for a list that is held, or away while another window swaps it in.</param>
    /// <exception cref="IOException">The list is held by another program, or away, past the wait it is given.</exception>
    /// <exception cref="UnauthorizedAccessException">The list may not be read.</exception>
    /// <exception cref="JsonException">The list is damaged.</exception>
    private static List<FileVersion> Listed(string folder, bool wait)
    {
        string list = Path.Combine(folder, ListName);
        if (!File.Exists(list) && !(Directory.Exists(folder) && Directory.EnumerateFiles(folder, "*.gz").Any()))
        {
            return [];
        }
        string text = wait ? AtomicFile.ReadText(list, expected: true) : File.ReadAllText(list);
        // The newest version is always kept, so a list of none is as damaged as one with a version that names no copy.
        return JsonSerializer.Deserialize<Kept>(text)?.Versions is { Count: > 0 } versions && versions.All(each => each?.Hash is { Length: > 0 })
            ? versions
            : throw new JsonException("The list of versions is damaged.");
    }

    private static byte[] Squeeze(byte[] bytes)
    {
        using MemoryStream held = new();
        using (GZipStream squeezed = new(held, CompressionLevel.Optimal, leaveOpen: true))
        {
            squeezed.Write(bytes);
        }
        return held.ToArray();
    }
}
