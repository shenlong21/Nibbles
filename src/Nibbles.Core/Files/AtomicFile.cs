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
        string target = FileLinks.End(path);
        bool exists = File.Exists(target);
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
        FileStreamOptions options = new() { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
        if (mode is { } made && !OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = made & OwnerOnly;
        }
        try
        {
            using (FileStream stream = new(temporary, options))
            {
                if (mode is { } exact && !OperatingSystem.IsWindows())
                {
                    // The create mode passes the umask; the file's own mode is set whole before a byte is in.
                    File.SetUnixFileMode(stream.SafeFileHandle, exact);
                }
                stream.Write(bytes);
                if (mode is { } again && !OperatingSystem.IsWindows())
                {
                    // Linux clears setuid and setgid on a write: set once more, so a file keeps them as it had them.
                    File.SetUnixFileMode(stream.SafeFileHandle, again);
                }
                stream.Flush(flushToDisk: true);
            }
            Attempted(() =>
            {
                if (inPlace)
                {
                    // Another name sees this file: a new one swapped in under one name would leave that name on the old bytes.
                    WriteInPlace(temporary, target, mode);
                }
                else
                {
                    SwapIn(temporary, target);
                }
            });
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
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
    private static void SwapIn(string temporary, string path)
    {
        if (File.Exists(path))
        {
            File.Replace(temporary, path, null);
        }
        else
        {
            File.Move(temporary, path);
        }
    }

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
            catch (Exception held) when (held is IOException or UnauthorizedAccessException && attempt < Attempts)
            {
                Thread.Sleep(attempt * Pause);
            }
        }
    }

    /// <summary>Text in an encoding, with the encoding's byte order mark where it has one.</summary>
    public static void Write(string path, string text, Encoding encoding) =>
        Write(path, [.. encoding.GetPreamble(), .. encoding.GetBytes(text)]);

    /// <summary>Text as UTF-8 without a byte order mark, as File.WriteAllText writes it.</summary>
    public static void Write(string path, string text) => Write(path, text, new UTF8Encoding(false));
}
