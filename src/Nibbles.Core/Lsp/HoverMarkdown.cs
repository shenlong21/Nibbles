using System.Text;

namespace Nibbles.Core.Lsp;

/// <summary>A block of what a hover says: fenced code, or a paragraph of prose.</summary>
public sealed record HoverBlock(bool Code, string Text, string? Language = null);

/// <summary>A run of a line of prose: plain, strong, or code.</summary>
public sealed record HoverSpan(string Text, bool Code = false, bool Strong = false);

/// <summary>A hover's Markdown as language servers write it, read into what a card shows: fenced code apart from the prose
/// between it, and in a line of prose its code spans, its strong words and its links' words, a backslash before
/// punctuation read as that character. Nothing else of Markdown is understood: a card shows words, not a page.</summary>
public static class HoverMarkdown
{
    /// <summary>The blocks of a text, in order; plain text is one block of prose as written.</summary>
    public static IReadOnlyList<HoverBlock> Blocks(string text, bool plain = false)
    {
        if (plain)
        {
            return string.IsNullOrWhiteSpace(text) ? [] : [new HoverBlock(false, text.Trim())];
        }
        List<HoverBlock> blocks = [];
        List<string> prose = [];
        List<string>? code = null;
        string? language = null;

        void EndProse()
        {
            if (prose.Count > 0)
            {
                blocks.Add(new HoverBlock(false, string.Join('\n', prose)));
                prose.Clear();
            }
        }

        foreach (string raw in text.Replace("\r\n", "\n").Split('\n'))
        {
            string line = raw.TrimEnd();
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                if (code is null)
                {
                    EndProse();
                    code = [];
                    string tag = line.TrimStart()[3..].Trim();
                    language = tag.Length > 0 ? tag : null;
                }
                else
                {
                    blocks.Add(new HoverBlock(true, string.Join('\n', code), language));
                    code = null;
                }
                continue;
            }
            if (code is not null)
            {
                code.Add(raw.TrimEnd('\r'));
            }
            else if (line.Length == 0 || line.Trim() is "---" or "***")
            {
                EndProse();
            }
            else
            {
                prose.Add(line.TrimStart('#', ' ') is var heading && line.StartsWith('#') ? $"**{heading}**" : line);
            }
        }
        if (code is not null)
        {
            blocks.Add(new HoverBlock(true, string.Join('\n', code), language));
        }
        EndProse();
        return blocks;
    }

    /// <summary>A line of prose as its runs.</summary>
    public static IReadOnlyList<HoverSpan> Spans(string line)
    {
        List<HoverSpan> spans = [];
        StringBuilder plain = new();
        bool strong = false;

        void Flush()
        {
            if (plain.Length > 0)
            {
                spans.Add(new HoverSpan(plain.ToString(), Strong: strong));
                plain.Clear();
            }
        }

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '\\' && i + 1 < line.Length && char.IsPunctuation(line[i + 1]))
            {
                plain.Append(line[++i]);
            }
            else if (c == '`')
            {
                int end = line.IndexOf('`', i + 1);
                if (end < 0)
                {
                    plain.Append(c);
                    continue;
                }
                Flush();
                spans.Add(new HoverSpan(line[(i + 1)..end], Code: true, Strong: strong));
                i = end;
            }
            else if (c == '*' && i + 1 < line.Length && line[i + 1] == '*')
            {
                Flush();
                strong = !strong;
                i++;
            }
            else if (c == '[')
            {
                int close = line.IndexOf("](", i, StringComparison.Ordinal);
                int end = close < 0 ? -1 : line.IndexOf(')', close);
                if (end < 0)
                {
                    plain.Append(c);
                    continue;
                }
                plain.Append(line, i + 1, close - i - 1);
                i = end;
            }
            else
            {
                plain.Append(c);
            }
        }
        Flush();
        return spans;
    }
}
