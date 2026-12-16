using System.Security.Cryptography;
using System.Text;
using Nibbles.Core.Files;

namespace Nibbles.Core.Text;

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

    /// <summary>What the next save writes in.</summary>
    public Encoding Encoding { get; set; }

    public string EncodingName => NameOf(Encoding);

    /// <summary>The encodings a file can be read again or saved in.</summary>
    public static IReadOnlyList<Encoding> Encodings { get; } =
    [
        Utf8, new UTF8Encoding(true, true), new UnicodeEncoding(false, true, true), new UnicodeEncoding(true, true, true),
        CodePagesEncodingProvider.Instance.GetEncoding(1252, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)!,
    ];

    public static string NameOf(Encoding encoding) => encoding.CodePage switch
    {
        65001 => encoding.GetPreamble().Length > 0 ? "UTF-8 BOM" : "UTF-8",
        1200 => "UTF-16 LE",
        1201 => "UTF-16 BE",
        12000 => "UTF-32 LE",
        1252 => "Windows-1252",
        28591 => "ISO-8859-1",
        _ => encoding.WebName,
    };

    /// <summary>The encoding an .editorconfig's <c>charset</c> names, or null for none it knows.</summary>
    public static Encoding? Charset(string? named) => named?.Trim().ToLowerInvariant() switch
    {
        "utf-8" => Encodings[0],
        "utf-8-bom" => Encodings[1],
        "utf-16le" => Encodings[2],
        "utf-16be" => Encodings[3],
        "latin1" => Encoding.GetEncoding(28591, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback),
        _ => null,
    };

    /// <summary>Reads a file, in the encoding it shows it is in, or in the one named. Line endings are part of the text, so
    /// they survive as they are.</summary>
    /// <exception cref="InvalidDataException">The file is not text, or not text in the encoding named.</exception>
    public static (TextFile File, string Text) Load(string path, Encoding? named = null)
    {
        byte[] bytes = System.IO.File.ReadAllBytes(path);
        (Encoding encoding, string text) = Read(bytes, named);
        return (new TextFile(path, encoding, bytes), text);
    }

    /// <summary>Reads bytes that came from anywhere (a file on a server, say) exactly as <see cref="Load"/> reads a file: in
    /// the encoding they show, or the one named. <see cref="Encode"/> gives the same bytes back from the text.</summary>
    /// <exception cref="InvalidDataException">The bytes are not text, or not text in the encoding named.</exception>
    public static (Encoding Encoding, string Text) Read(byte[] bytes, Encoding? named = null) =>
        named is null ? Decode(bytes) : (named, DecodeAs(bytes, named));

    /// <summary>The bytes of a text in an encoding, its byte order mark first where it has one, as <see cref="Save"/> writes
    /// them.</summary>
    /// <exception cref="EncoderFallbackException">The text holds a character the encoding cannot.</exception>
    public static byte[] Encode(string text, Encoding encoding) => [.. encoding.GetPreamble(), .. encoding.GetBytes(text)];

    private static string DecodeAs(byte[] bytes, Encoding encoding)
    {
        byte[] mark = encoding.GetPreamble();
        int skip = mark.Length > 0 && bytes.AsSpan().StartsWith(mark) ? mark.Length : 0;
        try
        {
            return encoding.GetString(bytes, skip, bytes.Length - skip);
        }
        catch (DecoderFallbackException)
        {
            throw new InvalidDataException($"The file is not {NameOf(encoding)} text.");
        }
    }

    /// <summary>Whether the file on disk differs from what was last read or written. A deleted file has changed.</summary>
    public bool HasChangedOnDisk() =>
        !System.IO.File.Exists(Path) || !SHA256.HashData(System.IO.File.ReadAllBytes(Path)).AsSpan().SequenceEqual(hash);

    /// <exception cref="EncoderFallbackException">The text holds a character the file's encoding cannot.</exception>
    public SaveResult Save(string text)
    {
        byte[] bytes = Encode(text, Encoding);
        if (HasChangedOnDisk())
        {
            return SaveResult.ChangedOnDisk;
        }

        AtomicFile.Write(Path, bytes);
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
                // A mark followed by what is not that encoding is no text this can read, as any other unreadable file.
                return (encoding, DecodeAs(bytes, encoding));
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
