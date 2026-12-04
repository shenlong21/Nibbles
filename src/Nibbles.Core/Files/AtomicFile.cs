using System.Text;

namespace Nibbles.Core.Files;

/// <summary>The one way a whole file is written: beside it first, then swapped in, so that a crash or a full disk never
/// leaves half a file where a whole one was. <c>File.WriteAll*</c> is banned everywhere else (src/BannedSymbols.txt).</summary>
public static class AtomicFile
{
    public static void Write(string path, ReadOnlySpan<byte> bytes)
    {
        string temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (FileStream stream = new(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            if (File.Exists(path))
            {
                // Replace keeps the file's own: its attributes, its permissions, its creation time.
                File.Replace(temporary, path, null);
            }
            else
            {
                File.Move(temporary, path);
            }
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }

    /// <summary>Text in an encoding, with the encoding's byte order mark where it has one.</summary>
    public static void Write(string path, string text, Encoding encoding) =>
        Write(path, [.. encoding.GetPreamble(), .. encoding.GetBytes(text)]);

    /// <summary>Text as UTF-8 without a byte order mark, as File.WriteAllText writes it.</summary>
    public static void Write(string path, string text) => Write(path, text, new UTF8Encoding(false));
}
