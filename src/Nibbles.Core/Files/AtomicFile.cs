using System.Text;

namespace Nibbles.Core.Files;

/// <summary>The one way a whole file is written: beside it first, then swapped in, so that a crash or a full disk never
/// leaves half a file where a whole one was. <c>File.WriteAll*</c> is banned everywhere else (src/BannedSymbols.txt).</summary>
public static class AtomicFile
{
    private const int Attempts = 10;
    private const int Pause = 10;

    /// <param name="path">The file.</param>
    /// <param name="bytes">All it holds.</param>
    /// <param name="ownerOnly">Off Windows, the file is made readable and writable by its owner alone (0600), from the moment
    /// it is created: for a secret. (On Windows a file in the user's profile is the user's already.)</param>
    public static void Write(string path, ReadOnlySpan<byte> bytes, bool ownerOnly = false)
    {
        string temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        FileStreamOptions options = new() { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
        if (ownerOnly && !OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }
        try
        {
            // Swapped in by a rename, so off Windows the file takes the new one's permissions.
            using (FileStream stream = new(temporary, options))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            SwapIn(temporary, path);
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }

    /// <summary>Windows refuses the swap while another program holds the file for a moment (Git reading it, a virus scanner,
    /// an indexer), so it is tried again for about half a second before the save is said to have failed.</summary>
    private static void SwapIn(string temporary, string path)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                if (File.Exists(path))
                {
                    // Replace keeps the file's own: its attributes, its permissions, its creation time.
                    File.Replace(temporary, path, null);
                }
                else
                {
                    File.Move(temporary, path);
                }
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
