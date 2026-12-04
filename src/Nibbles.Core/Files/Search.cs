using Nibbles.Core.Text;

namespace Nibbles.Core.Files;

/// <summary>A line holding what was searched for: where, and the line cut short around it.</summary>
public sealed record TextMatch(string File, int Line, int Column, int Length, string Preview);

public static class Search
{
    private const long LargestFile = 5 * 1024 * 1024;
    private const int PreviewLength = 160;

    /// <summary>How well a name answers what was typed, its characters in order; higher is better, null not at all.
    /// Characters that follow one another, begin a word or sit in the file's name rather than its folder count more.</summary>
    public static int? Score(string candidate, string typed)
    {
        if (typed.Length == 0)
        {
            return 0;
        }
        int name = candidate.LastIndexOfAny(['/', '\\']) + 1;
        // The file's own name first: a match wholly inside it beats one spread along the path.
        return Walk(name) is { } inName ? inName + 1000 : Walk(0);

        int? Walk(int from)
        {
            int score = 0, previous = -2, at = from;
            foreach (char wanted in typed)
            {
                if (wanted == ' ')
                {
                    continue;
                }
                while (at < candidate.Length && char.ToLowerInvariant(candidate[at]) != char.ToLowerInvariant(wanted))
                {
                    at++;
                }
                if (at == candidate.Length)
                {
                    return null;
                }
                bool startsWord = at == 0 || candidate[at - 1] is '/' or '\\' or '-' or '_' or '.' or ' '
                    || (char.IsUpper(candidate[at]) && char.IsLower(candidate[at - 1]));
                score += (at == previous + 1 ? 8 : 0) + (startsWord ? 6 : 0) + 1;
                previous = at++;
            }
            // Of two that match alike, the shorter is nearer to what was typed.
            return (score * 4) - (candidate.Length - from) / 4;
        }
    }

    /// <summary>Lines of the folder's text files that hold the query, one per line, up to <paramref name="most"/>.</summary>
    public static IReadOnlyList<TextMatch> InFiles(
        string folder, string query, bool matchCase, int most = 500, CancellationToken cancel = default)
    {
        List<TextMatch> found = [];
        if (query.Length == 0)
        {
            return found;
        }
        StringComparison comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        foreach (string file in Workspace.Find(folder, string.Empty, cancel))
        {
            cancel.ThrowIfCancellationRequested();
            string text;
            try
            {
                if (new FileInfo(file).Length > LargestFile)
                {
                    continue;
                }
                (_, text) = TextFile.Load(file);
            }
            catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidDataException
                or System.Text.DecoderFallbackException)
            {
                continue;
            }
            int number = 0;
            foreach (ReadOnlySpan<char> line in text.AsSpan().EnumerateLines())
            {
                number++;
                int column = line.IndexOf(query, comparison);
                if (column < 0)
                {
                    continue;
                }
                int start = Math.Max(0, column - 40);
                string preview = line[start..Math.Min(line.Length, start + PreviewLength)].ToString().Trim();
                found.Add(new TextMatch(file, number, column + 1, query.Length, preview));
                if (found.Count >= most)
                {
                    return found;
                }
            }
        }
        return found;
    }
}
