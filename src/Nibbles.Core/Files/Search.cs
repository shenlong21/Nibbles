using System.Text;
using System.Text.RegularExpressions;
using Nibbles.Core.Text;

namespace Nibbles.Core.Files;

/// <summary>What Find in Files looks for: the words, and whether their case must match, whether they must stand as whole
/// words, and whether they are a regular expression.</summary>
public sealed record SearchQuery(string Text, bool MatchCase = false, bool Words = false, bool Regex = false);

/// <summary>A stretch of a found line's text that matched: where it starts in <see cref="SearchLine.Text"/>, and how long it is.</summary>
public readonly record struct SearchSpan(int Start, int Length);

/// <summary>A line holding what was searched for, once however many times it matches: its file and line (from 1), where its
/// first match is in the line (its column, from 1, and length), and the line as shown, its indent left off and cut short
/// round the first match, with every match in it.</summary>
public sealed record SearchLine(string File, int Line, int Column, int Length, string Text, IReadOnlyList<SearchSpan> Spans);

/// <summary>A file holding what was searched for, and how many times.</summary>
public sealed record SearchedFile(string File, int Matches);

public static class Search
{
    private const long LargestFile = 5 * 1024 * 1024;
    private const int PreviewLength = 160;

    /// <summary>How much of a long line is shown before its first match.</summary>
    private const int PreviewContext = 40;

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

    /// <summary>How long a regular expression may take on one line before the search gives up on it.</summary>
    private static readonly TimeSpan PatternTime = TimeSpan.FromSeconds(1);

    /// <summary>Lines of the folder's text files that hold the query, one per line, up to <paramref name="most"/> lines.</summary>
    /// <exception cref="ArgumentException">The query is a regular expression that does not parse.</exception>
    public static IReadOnlyList<SearchLine> InFiles(string folder, SearchQuery query, int most = 500, CancellationToken cancel = default)
    {
        List<SearchLine> found = [];
        if (query.Text.Length == 0)
        {
            return found;
        }
        Regex? pattern = Pattern(query);
        StringComparison comparison = query.MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        foreach ((string file, string text) in Texts(folder, cancel))
        {
            int number = 0;
            foreach (ReadOnlySpan<char> line in text.AsSpan().EnumerateLines())
            {
                number++;
                List<SearchSpan> matches = pattern is null ? Plain(line, query.Text, comparison) : Matches(pattern, line.ToString());
                if (matches.Count == 0)
                {
                    continue;
                }
                found.Add(Shown(file, number, line, matches));
                if (found.Count >= most)
                {
                    return found;
                }
            }
        }
        return found;
    }

    /// <summary>A line of a file as a search would show it, with one stretch of it marked: where a language server says a
    /// name is used. <paramref name="number"/> counts from 1, <paramref name="column"/> from 0.</summary>
    public static SearchLine At(string file, int number, string line, int column, int length)
    {
        int from = Math.Clamp(column, 0, line.Length);
        return Shown(file, number, line, [new SearchSpan(from, Math.Clamp(length, 0, line.Length - from))]);
    }

    /// <summary>Every file of the folder that holds the query, with how often: what replacing it would change.</summary>
    /// <exception cref="ArgumentException">The query is a regular expression that does not parse.</exception>
    public static IReadOnlyList<SearchedFile> Matching(string folder, SearchQuery query, CancellationToken cancel = default) =>
        query.Text.Length == 0 ? [] : [.. Texts(folder, cancel)
            .Select(found => new SearchedFile(found.File, Replace(found.Text, query, string.Empty).Count))
            .Where(found => found.Matches > 0)];

    /// <summary>The text with every match replaced, line by line as it is searched, its line breaks kept; and how many
    /// there were. A regular expression's replacement may name its groups (<c>$1</c>); other words go in as they are.</summary>
    /// <exception cref="ArgumentException">The query is a regular expression that does not parse.</exception>
    public static (string Text, int Count) Replace(string text, SearchQuery query, string replacement)
    {
        if (query.Text.Length == 0)
        {
            return (text, 0);
        }
        Regex? pattern = Pattern(query);
        StringComparison comparison = query.MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        StringBuilder result = new(text.Length);
        int count = 0;
        int at = 0;
        while (at < text.Length)
        {
            int end = text.IndexOfAny(['\r', '\n'], at);
            end = end < 0 ? text.Length : end;
            string line = text[at..end];
            if (pattern is null)
            {
                count += Plain(line, query.Text, comparison).Count;
                result.Append(line.Replace(query.Text, replacement, comparison));
            }
            else
            {
                try
                {
                    int here = 0;
                    result.Append(pattern.Replace(line, match =>
                    {
                        if (match.Length == 0)
                        {
                            return match.Value;
                        }
                        here++;
                        return query.Regex ? match.Result(replacement) : replacement;
                    }));
                    count += here;
                }
                catch (RegexMatchTimeoutException)
                {
                    // A pattern too slow for this line leaves it as it is.
                    result.Append(line);
                }
            }
            int next = end;
            while (next < text.Length && text[next] is '\r' or '\n')
            {
                next++;
            }
            result.Append(text, end, next - end);
            at = next;
        }
        return (result.ToString(), count);
    }

    /// <summary>Replaces a query's matches in a file on disk, which keeps its encoding; how many were replaced.</summary>
    /// <exception cref="IOException">The file changed while it was being replaced in, or could not be written.</exception>
    /// <exception cref="EncoderFallbackException">The replacement has a character the file's encoding cannot hold.</exception>
    public static int ReplaceInFile(string path, SearchQuery query, string replacement)
    {
        (TextFile file, string text) = TextFile.Load(path);
        (string replaced, int count) = Replace(text, query, replacement);
        if (count > 0 && file.Save(replaced) == SaveResult.ChangedOnDisk)
        {
            throw new IOException("It changed while being replaced in.");
        }
        return count;
    }

    /// <summary>The folder's text files that are searched, each with its text: those too large or not text are passed over.</summary>
    private static IEnumerable<(string File, string Text)> Texts(string folder, CancellationToken cancel)
    {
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
                or DecoderFallbackException)
            {
                continue;
            }
            yield return (file, text);
        }
    }

    /// <summary>The query as a pattern where it needs one (whole words, or a regular expression); null for plain text.</summary>
    private static Regex? Pattern(SearchQuery query)
    {
        if (!query.Words && !query.Regex)
        {
            return null;
        }
        string text = query.Regex ? $"(?:{query.Text})" : Regex.Escape(query.Text);
        string whole = query.Words ? $@"\b{text}\b" : text;
        RegexOptions options = RegexOptions.CultureInvariant | (query.MatchCase ? RegexOptions.None : RegexOptions.IgnoreCase);
        return new Regex(whole, options, PatternTime);
    }

    private static List<SearchSpan> Plain(ReadOnlySpan<char> line, string text, StringComparison comparison)
    {
        List<SearchSpan> spans = [];
        int at = 0;
        while (at <= line.Length - text.Length)
        {
            int found = line[at..].IndexOf(text, comparison);
            if (found < 0)
            {
                break;
            }
            spans.Add(new SearchSpan(at + found, text.Length));
            at += found + text.Length;
        }
        return spans;
    }

    private static List<SearchSpan> Matches(Regex pattern, string line)
    {
        List<SearchSpan> spans = [];
        try
        {
            foreach (Match match in pattern.Matches(line))
            {
                // A pattern that matches nothing at all (an empty match) marks nothing to show.
                if (match.Length > 0)
                {
                    spans.Add(new SearchSpan(match.Index, match.Length));
                }
            }
        }
        catch (RegexMatchTimeoutException)
        {
            // A pattern too slow for this line passes it over.
        }
        return spans;
    }

    /// <summary>A found line as shown: its indent left off and, where it is long, cut round its first match, its spans moved
    /// with it and those past its end dropped.</summary>
    private static SearchLine Shown(string file, int number, ReadOnlySpan<char> line, List<SearchSpan> matches)
    {
        SearchSpan first = matches[0];
        int indent = line.Length - line.TrimStart().Length;
        int start = Math.Max(indent, first.Start - PreviewContext);
        int end = Math.Min(line.Length, start + PreviewLength);
        string shown = line[start..end].TrimEnd().ToString();
        List<SearchSpan> spans = [];
        foreach (SearchSpan span in matches)
        {
            int from = span.Start - start;
            int to = Math.Min(span.Start + span.Length - start, shown.Length);
            if (from >= 0 && to > from)
            {
                spans.Add(new SearchSpan(from, to - from));
            }
        }
        return new SearchLine(file, number, first.Start + 1, first.Length, shown, spans);
    }
}
