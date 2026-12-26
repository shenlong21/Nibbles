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
/// never gets in the way of what is being done: what cannot be written is let go. A list that is there and cannot be read (held
/// by another program, damaged) is never taken for an empty one: nothing of that file's history is written or removed. Windows
/// take turns at a file's history (<see cref="Turn"/>), so none finds a list another is swapping in, or undoes its version.</summary>
/// <param name="root">The folder the history is kept in.</param>
/// <param name="clock">The time now; the system's where none is given.</param>
/// <param name="turnMost">How long a version waits for another window's turn, which takes a few milliseconds, before it is let
/// go; 2 seconds where none is given.</param>
public sealed class FileHistory(string root, Func<DateTimeOffset>? clock = null, TimeSpan? turnMost = null)
{
    public const int Most = 100;
    public const int Days = 30;

    /// <summary>A text longer than this is not kept.</summary>
    public const int Longest = 2 * 1024 * 1024;

    private const string ListName = "versions.json";

    private static readonly TimeSpan Together = TimeSpan.FromMinutes(1);

    private readonly TimeSpan turnMost = turnMost ?? TimeSpan.FromSeconds(2);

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
            using Turn? turn = Turn.Take(folder, turnMost);
            if (turn is null)
            {
                return;
            }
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
                // One in use now is not old: the next start looks again.
                using Turn? turn = Turn.Take(folder, TimeSpan.Zero);
                string list = Path.Combine(folder, ListName);
                if (turn is not null && File.GetLastWriteTimeUtc(list) < oldest)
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

    private static bool IsHash(string? text) => text is { Length: SHA256.HashSizeInBytes * 2 } && text.All(char.IsAsciiHexDigitLower);

    private string FolderOf(string path) => Path.Combine(root, Hash(Encoding.UTF8.GetBytes(Paths.Key(path)))[..32]);

    private static string BlobOf(string folder, string hash) => Path.Combine(folder, hash + ".gz");

    /// <summary>The versions listed in a file's folder, the oldest first: none only where there is no list (nothing kept yet, or a
    /// first version cut short before its list was written).</summary>
    /// <param name="folder">The file's folder.</param>
    /// <param name="wait">Waits for a list another program holds.</param>
    /// <exception cref="IOException">The list is held by another program, past the wait it is given.</exception>
    /// <exception cref="UnauthorizedAccessException">The list may not be read.</exception>
    /// <exception cref="JsonException">The list is damaged.</exception>
    private static List<FileVersion> Listed(string folder, bool wait)
    {
        string list = Path.Combine(folder, ListName);
        string text;
        try
        {
            text = wait ? AtomicFile.ReadText(list) : File.ReadAllText(list);
        }
        catch (Exception failed) when (failed is FileNotFoundException or DirectoryNotFoundException)
        {
            return [];
        }
        // The newest version is always kept, so a list of none is as damaged as one with a version that names no copy.
        return JsonSerializer.Deserialize<Kept>(text)?.Versions is { Count: > 0 } versions && versions.All(each => IsHash(each?.Hash))
            ? versions
            : throw new JsonException("The list of versions is damaged.");
    }

    /// <summary>One window's turn at a file's history: a lock every Nibbles of this user shares, named by the folder. It is
    /// given back on the thread that took it, and by the system where a window ends in the middle.</summary>
    private sealed class Turn : IDisposable
    {
        private readonly Mutex mutex;

        private Turn(Mutex mutex) => this.mutex = mutex;

        /// <summary>Takes the turn, or gives null where another window has it past <paramref name="wait"/>, or where the name is
        /// something else's and no turn can be had.</summary>
        public static Turn? Take(string folder, TimeSpan wait)
        {
            string name = "Nibbles-history-" + Hash(Encoding.UTF8.GetBytes(Paths.Key(Path.GetFullPath(folder))));
            // Not this session's alone: on Linux each terminal a window is started from is a session of its own.
            Mutex mutex;
            try
            {
                mutex = new(false, name, new NamedWaitHandleOptions { CurrentUserOnly = true, CurrentSessionOnly = false });
            }
            catch (WaitHandleCannotBeOpenedException)
            {
                return null;
            }
            bool mine;
            try
            {
                mine = mutex.WaitOne(wait);
            }
            catch (AbandonedMutexException)
            {
                // A window ended in its turn: it is ours now.
                mine = true;
            }
            if (mine)
            {
                return new Turn(mutex);
            }
            mutex.Dispose();
            return null;
        }

        public void Dispose()
        {
            mutex.ReleaseMutex();
            mutex.Dispose();
        }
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
