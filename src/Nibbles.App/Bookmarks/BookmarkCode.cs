using Nibbles.Core.Files;
using Nibbles.Core.Text;

namespace Nibbles.App.Bookmarks;

/// <summary>The code on a bookmarked line of a file that is not open: read from the file once, and kept until the file
/// changes. A file too large to show whole, or with a line too long to, gives none.</summary>
internal sealed class BookmarkCode
{
    private readonly Dictionary<string, (DateTime Stamp, string[] Lines)> read = new(Paths.Comparer);

    /// <summary>The line (from zero) with its indent taken off, or nothing where it cannot be read.</summary>
    public string Of(string path, int line)
    {
        string[] lines = Lines(path);
        return line >= 0 && line < lines.Length ? lines[line].Trim() : string.Empty;
    }

    /// <summary>Lets a file go, so that it is read again.</summary>
    public void Forget(string path) => read.Remove(path);

    private string[] Lines(string path)
    {
        try
        {
            FileInfo info = new(path);
            if (!info.Exists)
            {
                return [];
            }
            if (read.TryGetValue(path, out (DateTime Stamp, string[] Lines) kept) && kept.Stamp == info.LastWriteTimeUtc)
            {
                return kept.Lines;
            }
            string[] lines = info.Length > Limits.HighlightedText ? [] : Split(TextFile.Load(path).Text);
            read[path] = (info.LastWriteTimeUtc, lines);
            return lines;
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return [];
        }
    }

    private static string[] Split(string text) => LargeText.LongestLine(text) >= LargeText.HugeLine ? [] : text.Split('\n');
}
