namespace Nibbles.Core.SourceControl;

/// <summary>What Git says of a file against what is staged of it.</summary>
/// <param name="Output">The diff, with no lines around the changes; empty where nothing differs.</param>
/// <param name="Tracked">Whether Git keeps the file: one it does not differs from nothing.</param>
public sealed record FileDiff(string Output, bool Tracked)
{
    public IReadOnlyList<ChangeHunk> Hunks { get; } = Git.ParseHunks(Output);
}

/// <summary>The staged lines of a file as Git compares them, which an open text is compared with again and again without
/// asking Git. They are worked out from Git's own diff and the text it was of, not read as they are stored: that is before
/// line endings and filters are applied, and could differ from the file in every line.</summary>
public sealed class StagedText
{
    /// <summary>Ends a last line that has no break, which no other line holds: such a line differs from one with a break.</summary>
    private const char NoBreak = '\n';

    private const char ByteOrderMark = '\uFEFF';

    private readonly string[] lines;

    /// <summary>Whether a carriage return is part of its line, as where the file is stored with them.</summary>
    private readonly bool returns;

    private StagedText(string[] lines, bool returns)
    {
        this.lines = lines;
        this.returns = returns;
    }

    /// <summary>The staged lines, to compare with <see cref="LinesOf"/> a text.</summary>
    public string[] Lines => lines;

    /// <summary>The staged text of a file whose text on disk is <paramref name="saved"/>; null for a file Git does not keep, for
    /// one it shows no lines of (a binary file, a conflict), and where the diff is not of that text.</summary>
    public static StagedText? From(string saved, FileDiff diff)
    {
        if (!diff.Tracked)
        {
            return null;
        }
        if (diff.Output.Length == 0)
        {
            return new StagedText(Split(saved, returns: false), returns: false);
        }
        List<Change> changes = Changes(diff.Output);
        if (changes.Count == 0)
        {
            return null;
        }
        bool returns = changes.Any(change => change.Before.Concat(change.After).Any(line => line.TrimEnd(NoBreak).EndsWith('\r')));
        string[] now = Split(saved, returns);
        List<string> staged = new(now.Length);
        int at = 0;
        foreach (Change change in changes)
        {
            if (change.Start < at || change.Start + change.After.Count > now.Length)
            {
                return null;
            }
            staged.AddRange(now[at..change.Start]);
            staged.AddRange(change.Before);
            for (int i = 0; i < change.After.Count; i++)
            {
                // A line Git's output could not be read as text says nothing of whose it is.
                if (change.After[i] != now[change.Start + i] && !change.After[i].Contains('\uFFFD'))
                {
                    return null;
                }
            }
            at = change.Start + change.After.Count;
        }
        staged.AddRange(now[at..]);
        return new StagedText([.. staged], returns);
    }

    /// <summary>A text's lines as they are compared with the staged ones.</summary>
    public string[] LinesOf(string text) => Split(text, returns);

    /// <summary>The change where lines of the staged text are replaced by lines of another; all from zero, either count may
    /// be.</summary>
    public ChangeHunk Hunk(int start, int count, int nowStart, int nowCount)
    {
        string[] before = lines[start..(start + count)];
        return new ChangeHunk(
            nowCount == 0 ? new ChangeMark(MarkKind.Deleted, nowStart, 0)
                : new ChangeMark(count == 0 ? MarkKind.Added : MarkKind.Modified, nowStart + 1, nowCount),
            [.. before.Select(line => line.TrimEnd(NoBreak).TrimEnd('\r'))],
            before.Length > 0 && before[^1].EndsWith(NoBreak));
    }

    private static string[] Split(string text, bool returns)
    {
        if (text.Length == 0)
        {
            return [];
        }
        string[] lines = text.Split('\n');
        if (lines[^1].Length == 0)
        {
            lines = lines[..^1];
        }
        else
        {
            lines[^1] += NoBreak;
        }
        if (!returns)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i] = WithoutReturn(lines[i]);
            }
        }
        return lines;
    }

    private static string WithoutReturn(string line) => line.EndsWith('\r') ? line[..^1] : line;

    /// <summary>The changes a diff lists, each with where it is in the file as it is and the lines of either side.</summary>
    private static List<Change> Changes(string output)
    {
        List<Change> changes = [];
        Change? change = null;
        List<string>? side = null;
        foreach (string line in output.Split('\n'))
        {
            if (line.StartsWith("@@ ", StringComparison.Ordinal))
            {
                (int before, _, int first, int added) = Git.Hunk(line);
                change = new Change(added == 0 ? first : first - 1, before <= 1, [], []);
                changes.Add(change);
            }
            else if (change is null || line.Length == 0)
            {
                continue;
            }
            else if (line[0] is '-' or '+')
            {
                side = line[0] == '-' ? change.Before : change.After;
                bool top = side.Count == 0 && (line[0] == '-' ? change.AtTop : change.Start == 0);
                // The mark that begins a file is no part of the text an editor holds.
                side.Add(top ? line[1..].TrimStart(ByteOrderMark) : line[1..]);
            }
            else if (line[0] == '\\' && side is { Count: > 0 })
            {
                side[^1] += NoBreak;
            }
        }
        return changes;
    }

    /// <param name="Start">The line (from zero) of the file as it is that <paramref name="After"/> begins at.</param>
    /// <param name="AtTop">Whether <paramref name="Before"/> begins the staged file.</param>
    /// <param name="Before">The staged lines.</param>
    /// <param name="After">The lines in their place.</param>
    private sealed record Change(int Start, bool AtTop, List<string> Before, List<string> After);
}
