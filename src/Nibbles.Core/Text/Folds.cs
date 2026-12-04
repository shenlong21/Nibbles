namespace Nibbles.Core.Text;

/// <summary>A block that folds: the line that heads it stays, and the lines after it down to the last one go.
/// Lines count from one.</summary>
public sealed record Fold(int Start, int End);

/// <summary>Where a text folds, as VS Code finds it without a language server.</summary>
public static class Folds
{
    /// <summary>By indentation: a line heads the more deeply indented lines after it.</summary>
    public static IReadOnlyList<Fold> ByIndentation(IReadOnlyList<string> lines, int tabSize = 4)
    {
        List<Fold> folds = [];
        Stack<(int Indent, int Line)> open = new();
        int lastText = 0;
        for (int i = 0; i < lines.Count; i++)
        {
            if (Indent(lines[i], tabSize) is not { } indent)
            {
                continue;
            }
            Close(indent);
            open.Push((indent, i + 1));
            lastText = i + 1;
        }
        Close(-1);
        return [.. folds.OrderBy(fold => fold.Start)];

        // Ends every block headed at this indentation or deeper, at the last line with text.
        void Close(int indent)
        {
            while (open.Count > 0 && open.Peek().Indent >= indent)
            {
                (_, int start) = open.Pop();
                if (lastText > start)
                {
                    folds.Add(new Fold(start, lastText));
                }
            }
        }
    }

    /// <summary>A Markdown document by its headings, each down to the next of its level or higher, and its code blocks.</summary>
    public static IReadOnlyList<Fold> ForMarkdown(IReadOnlyList<string> lines)
    {
        List<Fold> folds = [];
        Stack<(int Level, int Line)> headings = new();
        int lastText = 0, fence = 0;
        string marker = string.Empty;
        for (int i = 0; i < lines.Count; i++)
        {
            string line = lines[i].TrimStart();
            int number = i + 1;
            if (fence > 0)
            {
                if (line.StartsWith(marker, StringComparison.Ordinal))
                {
                    folds.Add(new Fold(fence, number));
                    fence = 0;
                }
            }
            else if (line.StartsWith("```", StringComparison.Ordinal) || line.StartsWith("~~~", StringComparison.Ordinal))
            {
                (fence, marker) = (number, line[..3]);
            }
            else if (line.StartsWith('#'))
            {
                int level = line.TakeWhile(c => c == '#').Count();
                if (level <= 6 && level < line.Length && line[level] == ' ')
                {
                    Close(level);
                    headings.Push((level, number));
                }
            }
            if (line.Length > 0)
            {
                lastText = number;
            }
        }
        Close(1);
        return [.. folds.OrderBy(fold => fold.Start)];

        void Close(int level)
        {
            while (headings.Count > 0 && headings.Peek().Level >= level)
            {
                (_, int start) = headings.Pop();
                if (lastText > start)
                {
                    folds.Add(new Fold(start, lastText));
                }
            }
        }
    }

    /// <summary>The blocks a line is inside, outermost first, whose heading lines are above it.</summary>
    public static IReadOnlyList<Fold> Enclosing(IReadOnlyList<Fold> folds, int line) =>
        [.. folds.Where(fold => fold.Start < line && fold.End >= line).OrderBy(fold => fold.Start)];

    private static int? Indent(string line, int tabSize)
    {
        int width = 0;
        foreach (char c in line)
        {
            if (c == ' ')
            {
                width++;
            }
            else if (c == '\t')
            {
                width += tabSize - (width % tabSize);
            }
            else if (c is not '\r')
            {
                return width;
            }
        }
        return null;
    }
}
