namespace Nibbles.Core.Lsp;

/// <summary>A Markdown file's headings as its symbols, so that Go to Symbol works with no language server.</summary>
public static class MarkdownHeadings
{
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
        return found;
    }
}
