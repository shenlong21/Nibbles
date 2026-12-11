namespace Nibbles.Core.Text;

/// <summary>A stretch of a text, from <see cref="Start"/> for <see cref="Length"/> characters.</summary>
public readonly record struct Stretch(int Start, int Length)
{
    public int End => Start + Length;
}

/// <summary>What Delete to Line End and Delete to Line Start take: from each caret to its line's end or start, never past
/// the line, so a line break is never taken. A selection gives its own stretch.</summary>
public static class LineEdits
{
    /// <summary>The stretches to delete, first to last, none empty and none touching another. Each selection is a start
    /// and an end offset (equal for a caret, either way round for a selection).</summary>
    public static IReadOnlyList<Stretch> Along(string text, IEnumerable<(int Start, int End)> selections, bool toEnd)
    {
        List<(int Start, int End)> stretches = [];
        foreach ((int a, int b) in selections)
        {
            int start = Math.Clamp(Math.Min(a, b), 0, text.Length);
            int end = Math.Clamp(Math.Max(a, b), 0, text.Length);
            if (start == end)
            {
                (start, end) = toEnd ? (start, LineEnd(text, start)) : (LineStart(text, start), start);
            }
            if (end > start)
            {
                stretches.Add((start, end));
            }
        }
        stretches.Sort();
        List<Stretch> merged = [];
        foreach ((int start, int end) in stretches)
        {
            if (merged.Count > 0 && start <= merged[^1].End)
            {
                merged[^1] = new Stretch(merged[^1].Start, Math.Max(merged[^1].End, end) - merged[^1].Start);
            }
            else
            {
                merged.Add(new Stretch(start, end - start));
            }
        }
        return merged;
    }

    private static int LineEnd(string text, int offset)
    {
        int end = text.AsSpan(offset).IndexOfAny('\r', '\n');
        return end < 0 ? text.Length : offset + end;
    }

    private static int LineStart(string text, int offset) =>
        text.AsSpan(0, offset).LastIndexOfAny('\r', '\n') + 1;
}
