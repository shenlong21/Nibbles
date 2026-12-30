using System.Text;

namespace Nibbles.Core.Files;

/// <summary>The one way a whole file is written: beside it first, then swapped in, so that a crash or a full disk never
/// leaves half a file where a whole one was. <c>File.WriteAll*</c> is banned everywhere else (src/BannedSymbols.txt).
/// The file stays what it was: a symbolic link is followed to the file it names, which takes the bytes; off Windows the new
/// file has the old one's permissions; a file another hard link names is written in place, so every name sees the change;
/// a file this user may not write (read-only) is refused before anything is written.</summary>
public static class AtomicFile
{
    private const int Attempts = 10;
    private const int Pause = 10;
    private const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    /// <param name="path">The file.</param>
    /// <param name="bytes">All it holds.</param>
    /// <param name="ownerOnly">Off Windows, the file is made readable and writable by its owner alone (0600), from the moment
    /// it is created: for a secret. (On Windows a file in the user's profile is the user's already.)</param>
    /// <exception cref="UnauthorizedAccessException">The file is read-only, or not this user's to write.</exception>
    public static void Write(string path, ReadOnlySpan<byte> bytes, bool ownerOnly = false)
    {
        Beside plan = Plan(path, ownerOnly, replace: true);
        try
        {
            using (FileStream stream = new(plan.Temporary, plan.Options))
            {
                Open(stream, plan);
                stream.Write(bytes);
                Seal(stream, plan);
            }
            Attempted(() => Place(plan));
        }
        finally
        {
            Discard(plan);
        }
    }

    /// <summary>A file written from a stream of pieces, as <see cref="Write(string, ReadOnlySpan{byte}, bool)"/> writes bytes:
    /// beside the file first, then swapped in, so a download that is stopped or fails leaves the file as it was (or not there)
    /// and nothing beside it.</summary>
    /// <param name="path">The file.</param>
    /// <param name="fill">Writes the file's bytes into the stream it is given.</param>
    /// <param name="replace">Whether a file that is there may be replaced. Where it may not, a file there before or one that
    /// appears while the bytes are written is never taken the place of: the move refuses.</param>
    /// <param name="cancel">Stops the writing; the file beside is removed.</param>
    /// <exception cref="IOException">The file is there and <paramref name="replace"/> is false, or the disk refused.</exception>
    /// <exception cref="UnauthorizedAccessException">The file is read-only, or not this user's to write.</exception>
    /// <exception cref="OperationCanceledException">Stopped.</exception>
    public static async Task WriteAsync(string path, Func<Stream, CancellationToken, Task> fill, bool replace, CancellationToken cancel = default)
    {
        Beside plan = Plan(path, ownerOnly: false, replace);
        try
        {
            await using (FileStream stream = new(plan.Temporary, plan.Options))
            {
                Open(stream, plan);
                await fill(stream, cancel);
                cancel.ThrowIfCancellationRequested();
                Seal(stream, plan);
            }
            await AttemptedAsync(() => Place(plan), cancel);
        }
        finally
        {
            Discard(plan);
        }
    }

    /// <summary>Renames a file over another on the same disk, whole or not at all, trying again as a write does while another
    /// program holds either for a moment.</summary>
    /// <exception cref="IOException">The disk refused.</exception>
    /// <exception cref="UnauthorizedAccessException">A file is read-only, or not this user's to write.</exception>
    public static void MoveOver(string from, string to) => MoveOver(from, to, null);

    /// <summary>The same, with a test's look at each refusal: <paramref name="refused"/> is run before the next attempt.</summary>
    internal static void MoveOver(string from, string to, Action? refused) => Attempted(() =>
    {
        try
        {
            File.Move(from, to, overwrite: true);
        }
        catch (Exception held) when (refused is not null && held is (IOException or UnauthorizedAccessException))
        {
            refused();
            throw;
        }
    });

    /// <summary>Where a file is to be written beside, and how it is to end up.</summary>
    private sealed record Beside(string Target, bool Replace, string Temporary, FileStreamOptions Options, UnixFileMode? Mode, bool InPlace);

    private static Beside Plan(string path, bool ownerOnly, bool replace)
    {
        string target = FileLinks.End(path);
        bool exists = File.Exists(target);
        if (exists && !replace)
        {
            throw new IOException($"{target} is there already.");
        }
        if (exists)
        {
            RefuseUnwritable(target);
        }
        UnixFileMode? mode = OperatingSystem.IsWindows() ? null
            : ownerOnly ? OwnerOnly
            : exists ? File.GetUnixFileMode(target)
            : null;
        bool inPlace = exists && FileLinks.Count(target) > 1;

        string temporary = $"{target}.{Guid.NewGuid():N}.tmp";
        FileStreamOptions options = new() { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None, Options = FileOptions.Asynchronous };
        if (mode is { } made && !OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = made & OwnerOnly;
        }
        return new Beside(target, replace, temporary, options, mode, inPlace);
    }

    private static void Open(FileStream stream, Beside plan)
    {
        if (plan.Mode is { } exact && !OperatingSystem.IsWindows())
        {
            // The create mode passes the umask; the file's own mode is set whole before a byte is in.
            File.SetUnixFileMode(stream.SafeFileHandle, exact);
        }
    }

    private static void Seal(FileStream stream, Beside plan)
    {
        if (plan.Mode is { } again && !OperatingSystem.IsWindows())
        {
            // Linux clears setuid and setgid on a write: set once more, so a file keeps them as it had them.
            File.SetUnixFileMode(stream.SafeFileHandle, again);
        }
        stream.Flush(flushToDisk: true);
    }

    private static void Place(Beside plan)
    {
        if (plan.InPlace)
        {
            // Another name sees this file: a new one swapped in under one name would leave that name on the old bytes.
            WriteInPlace(plan.Temporary, plan.Target, plan.Mode);
        }
        else
        {
            SwapIn(plan.Temporary, plan.Target, plan.Replace);
        }
    }

    private static void Discard(Beside plan)
    {
        if (File.Exists(plan.Temporary))
        {
            File.Delete(plan.Temporary);
        }
    }

    /// <summary>A file this user may not write is refused at once, as the rename that swaps it in would write it anyway off
    /// Windows, and on Windows be refused only after every attempt. A file held a moment by another program is left to the
    /// attempts.</summary>
    private static void RefuseUnwritable(string path)
    {
        try
        {
            using FileStream probe = new(path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        }
        catch (IOException)
        {
            // Held by another program for now: the swap tries again.
        }
    }

    /// <summary>The written copy's bytes put into the file itself, once the copy is whole on the disk; off Windows the file
    /// is given its mode before the bytes (a secret's <c>0600</c>) and after them (the setuid and setgid a write clears).</summary>
    private static void WriteInPlace(string temporary, string path, UnixFileMode? mode)
    {
        using FileStream from = new(temporary, FileMode.Open, FileAccess.Read, FileShare.Read);
        using FileStream to = new(path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        if (mode is { } before && !OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(to.SafeFileHandle, before);
        }
        from.CopyTo(to);
        to.SetLength(to.Position);
        if (mode is { } after && !OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(to.SafeFileHandle, after);
        }
        to.Flush(flushToDisk: true);
    }

    /// <summary>Off Windows the rename takes the new file's mode, which was given it before; on Windows Replace keeps the
    /// file's attributes and creation time.</summary>
    private static void SwapIn(string temporary, string path, bool replace)
    {
        if (replace && File.Exists(path))
        {
            File.Replace(temporary, path, null);
        }
        else
        {
            if (!replace && File.Exists(path))
            {
                throw new Taken($"{path} is there already.");
            }
            File.Move(temporary, path);
        }
    }

    /// <summary>A file that may not be replaced is there: no attempt again will change that.</summary>
    private sealed class Taken(string words) : IOException(words);

    /// <summary>Windows refuses a swap, or a write in place, while another program holds the file for a moment (Git reading
    /// it, a virus scanner, an indexer), so it is tried again for about half a second before the save is said to have
    /// failed.</summary>
    private static void Attempted(Action place)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                place();
                return;
            }
            catch (Exception held) when (held is (IOException and not Taken) or UnauthorizedAccessException && attempt < Attempts)
            {
                Thread.Sleep(attempt * Pause);
            }
        }
    }

    /// <summary>A file's whole text, as UTF-8 or as its byte order mark says. A file another program holds for a moment is
    /// tried again as a write is; one that is not there is said to be so at once.</summary>
    public static string ReadText(string path)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                return File.ReadAllText(path);
            }
            catch (Exception held) when (held is (IOException and not FileNotFoundException and not DirectoryNotFoundException) or UnauthorizedAccessException && attempt < Attempts)
            {
                Thread.Sleep(attempt * Pause);
            }
        }
    }

    /// <summary>The same as <see cref="Attempted"/>, waiting without holding a thread.</summary>
    private static async Task AttemptedAsync(Action place, CancellationToken cancel)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                place();
                return;
            }
            catch (Exception held) when (held is (IOException and not Taken) or UnauthorizedAccessException && attempt < Attempts)
            {
                await Task.Delay(attempt * Pause, cancel);
            }
        }
    }

    /// <summary>Text in an encoding, with the encoding's byte order mark where it has one.</summary>
    public static void Write(string path, string text, Encoding encoding) =>
        Write(path, [.. encoding.GetPreamble(), .. encoding.GetBytes(text)]);

    /// <summary>Text as UTF-8 without a byte order mark, as File.WriteAllText writes it.</summary>
    public static void Write(string path, string text) => Write(path, text, new UTF8Encoding(false));
}
