namespace Nibbles.Core.SourceControl;

/// <summary>One change of a file against what is staged: its mark, and the lines it took the place of.</summary>
/// <param name="Mark">Where it is in the file as it is.</param>
/// <param name="Before">The staged lines it replaced or removed; none for lines that are only new.</param>
/// <param name="OpenEnd">Whether the last of <paramref name="Before"/> ended the staged file with no line break.</param>
public sealed record ChangeHunk(ChangeMark Mark, IReadOnlyList<string> Before, bool OpenEnd)
{
    /// <summary>The change on a line (from one) of the file: one of its lines, or either line beside a removal.</summary>
    public static ChangeHunk? At(IReadOnlyList<ChangeHunk> hunks, int line) => hunks.FirstOrDefault(hunk => hunk.Mark.Count == 0
        ? line == hunk.Mark.First || line == hunk.Mark.First + 1
        : line >= hunk.Mark.First && line < hunk.Mark.First + hunk.Mark.Count);

    /// <summary>The edit to <paramref name="text"/> that puts the staged lines back, ending them as the text ends its
    /// lines.</summary>
    public (int Start, int Length, string Text) Restore(string text, string newLine)
    {
        // A removal sits after the line it names; lines that are there begin at the one it names.
        int start = LineStart(text, Mark.Count == 0 ? Mark.First : Mark.First - 1);
        int end = LineStart(text, Mark.Count == 0 ? Mark.First : Mark.First - 1 + Mark.Count);
        string lines = string.Concat(Before.Select(line => line + newLine));
        if (end == text.Length && lines.Length > 0 && OpenEnd)
        {
            lines = lines[..^newLine.Length];
        }
        // Put back after a last line that has no break of its own.
        if (start == text.Length && start > 0 && text[^1] != '\n' && lines.Length > 0)
        {
            lines = newLine + lines;
        }
        return (start, end - start, lines);
    }

    /// <summary>Where a line (from zero) starts; the text's end for one past the last.</summary>
    private static int LineStart(string text, int line)
    {
        int at = 0;
        for (int i = 0; i < line; i++)
        {
            int next = text.IndexOf('\n', at);
            if (next < 0)
            {
                return text.Length;
            }
            at = next + 1;
        }
        return at;
    }
}
