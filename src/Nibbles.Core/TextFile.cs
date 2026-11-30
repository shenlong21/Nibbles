using System.Security.Cryptography;
using System.Text;

namespace Nibbles.Core;

public enum SaveResult
{
    Saved,

    /// <summary>The file changed on disk since it was read, so nothing was written.</summary>
    ChangedOnDisk,
}

/// <summary>A text file on disk: how it is encoded, and what it held when last read or written, so that saving
/// keeps the encoding and never overwrites someone else's change.</summary>
public sealed class TextFile
{
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private byte[] hash;

    private TextFile(string path, Encoding encoding, byte[] bytes)
    {
        Path = path;
        Encoding = encoding;
        hash = SHA256.HashData(bytes);
    }

    public string Path { get; }

    public Encoding Encoding { get; }

    public string EncodingName => Encoding.CodePage switch
    {
        65001 => Encoding.GetPreamble().Length > 0 ? "UTF-8 BOM" : "UTF-8",
        1200 => "UTF-16 LE",
        1201 => "UTF-16 BE",
        12000 => "UTF-32 LE",
        1252 => "Windows-1252",
        _ => Encoding.WebName,
    };

    /// <summary>Reads a file. Line endings are part of the text, so they survive as they are.</summary>
    /// <exception cref="InvalidDataException">The file is not text.</exception>
    public static (TextFile File, string Text) Load(string path)
    {
        byte[] bytes = System.IO.File.ReadAllBytes(path);
        (Encoding encoding, string text) = Decode(bytes);
        return (new TextFile(path, encoding, bytes), text);
    }

    /// <summary>Whether the file on disk differs from what was last read or written. A deleted file has changed.</summary>
    public bool HasChangedOnDisk() =>
        !System.IO.File.Exists(Path) || !SHA256.HashData(System.IO.File.ReadAllBytes(Path)).AsSpan().SequenceEqual(hash);

    /// <exception cref="EncoderFallbackException">The text holds a character the file's encoding cannot.</exception>
    public SaveResult Save(string text)
    {
        byte[] bytes = [.. Encoding.GetPreamble(), .. Encoding.GetBytes(text)];
        if (HasChangedOnDisk())
        {
            return SaveResult.ChangedOnDisk;
        }

        // Written beside the file and then swapped in, so a crash never leaves half a file.
        string temporary = $"{Path}.{Guid.NewGuid():N}.tmp";
        try
        {
            System.IO.File.WriteAllBytes(temporary, bytes);
            System.IO.File.Replace(temporary, Path, null);
        }
        finally
        {
            System.IO.File.Delete(temporary);
        }
        hash = SHA256.HashData(bytes);
        return SaveResult.Saved;
    }

    private static (Encoding, string) Decode(byte[] bytes)
    {
        // UTF-32 LE comes before UTF-16 LE, whose mark begins it.
        Encoding[] marked =
        [
            new UTF32Encoding(false, true, true), new UTF8Encoding(true, true),
            new UnicodeEncoding(false, true, true), new UnicodeEncoding(true, true, true),
        ];
        foreach (Encoding encoding in marked)
        {
            byte[] mark = encoding.GetPreamble();
            if (bytes.AsSpan().StartsWith(mark))
            {
                return (encoding, encoding.GetString(bytes, mark.Length, bytes.Length - mark.Length));
            }
        }
        if (Array.IndexOf(bytes, (byte)0) >= 0)
        {
            throw new InvalidDataException("This is not a text file.");
        }
        try
        {
            return (Utf8, Utf8.GetString(bytes));
        }
        catch (DecoderFallbackException)
        {
            Encoding western = CodePagesEncodingProvider.Instance.GetEncoding(
                1252, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)!;
            return (western, western.GetString(bytes));
        }
    }
}
