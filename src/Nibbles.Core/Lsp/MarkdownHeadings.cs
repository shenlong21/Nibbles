namespace Nibbles.Core.Lsp;

/// <summary>A Markdown file's headings as its symbols, so that Go to Symbol works with no language server.</summary>
public static class MarkdownHeadings
{
    /// <summary>The headings; each one's range runs from its line to the last line before the next heading of its level or
    /// higher (or to the text's end), as the section it heads.</summary>
    public static IReadOnlyList<LspSymbol> Of(string text)
    {
        List<LspSymbol> found = [];
        bool fenced = false;
        int line = -1;
        foreach (ReadOnlySpan<char> raw in text.AsSpan().EnumerateLines())
        {
            line++;
            ReadOnlySpan<char> trimmed = raw.TrimStart(' ');
            if (trimmed.StartsWith("```") || trimmed.StartsWith("~~~"))
            {
                fenced = !fenced;
                continue;
            }
            int level = trimmed.Length - trimmed.TrimStart('#').Length;
            // A '#' in a code block is that language's, and one with no space after it is no heading.
            if (fenced || level is 0 or > 6 || trimmed.Length <= level || trimmed[level] != ' ')
            {
                continue;
            }
            string name = trimmed[level..].Trim().TrimEnd('#').TrimEnd().ToString();
            if (name.Length > 0)
            {
                found.Add(new LspSymbol(name, KindBadges.Heading, new LspPosition(line, 0), level - 1));
            }
        }
        return [.. found.Select((heading, index) => heading with { Range = Section(found, index, line) })];
    }

    // The section's end is the line before the next heading that is not deeper; the last line of the text where none is.
    private static LspRange Section(List<LspSymbol> headings, int index, int lastLine)
    {
        LspSymbol heading = headings[index];
        int end = lastLine;
        for (int next = index + 1; next < headings.Count; next++)
        {
            if (headings[next].Depth <= heading.Depth)
            {
                end = headings[next].At.Line - 1;
                break;
            }
        }
        return new LspRange(heading.At, new LspPosition(Math.Max(end, heading.At.Line), 0));
    }
}
