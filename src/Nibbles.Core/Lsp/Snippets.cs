using System.Text;

namespace Nibbles.Core.Lsp;

/// <summary>A completion's snippet as plain text: what it puts in the text, and where the caret goes.</summary>
/// <param name="Text">The text, its tab stops taken out and their placeholders left as the words they hold.</param>
/// <param name="Caret">Where the caret goes in it: the first tab stop (<c>$1</c>), else the last (<c>$0</c>), else its end.</param>
public readonly record struct PlainSnippet(string Text, int Caret);

/// <summary>Turns a language server's snippet (<c>"name": "$1"</c>, <c>${1:"small"}</c>) into plain text, as the editor has no
/// tab stops to step through: a placeholder keeps its words, a choice its first, a variable its default; <c>\$</c>, <c>\}</c>
/// and <c>\\</c> are the characters they escape.</summary>
public static class Snippets
{
    public static PlainSnippet Plain(string snippet)
    {
        StringBuilder text = new();
        Dictionary<int, int> stops = [];
        int at = 0;
        Read(snippet, ref at, text, stops, inside: false);
        int caret = stops.Keys.Where(n => n > 0).Order().Select(n => stops[n]).Cast<int?>().FirstOrDefault()
            ?? (stops.TryGetValue(0, out int last) ? last : text.Length);
        return new PlainSnippet(text.ToString(), caret);
    }

    /// <summary>Reads to the end, or (inside a placeholder) to its closing brace, which it reads too.</summary>
    private static void Read(string s, ref int i, StringBuilder text, Dictionary<int, int> stops, bool inside)
    {
        while (i < s.Length)
        {
            char c = s[i];
            if (c == '\\' && i + 1 < s.Length && s[i + 1] is '$' or '}' or '\\' or ',' or '|')
            {
                text.Append(s[i + 1]);
                i += 2;
            }
            else if (inside && c == '}')
            {
                i++;
                return;
            }
            else if (c == '$' && i + 1 < s.Length && char.IsDigit(s[i + 1]))
            {
                i++;
                Mark(stops, Number(s, ref i), text.Length);
            }
            else if (c == '$' && i + 1 < s.Length && s[i + 1] == '{')
            {
                i += 2;
                Brace(s, ref i, text, stops);
            }
            else if (c == '$' && i + 1 < s.Length && (char.IsLetter(s[i + 1]) || s[i + 1] == '_'))
            {
                // A variable with no default: nothing to put.
                i++;
                while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_'))
                {
                    i++;
                }
            }
            else
            {
                text.Append(c);
                i++;
            }
        }
    }

    /// <summary>What follows <c>${</c>: a tab stop, a placeholder, a choice or a variable, to its closing brace.</summary>
    private static void Brace(string s, ref int i, StringBuilder text, Dictionary<int, int> stops)
    {
        int? number = i < s.Length && char.IsDigit(s[i]) ? Number(s, ref i) : null;
        if (number is null)
        {
            while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_'))
            {
                i++;
            }
        }
        else
        {
            Mark(stops, number.Value, text.Length);
        }
        if (i < s.Length && s[i] == ':')
        {
            i++;
            Read(s, ref i, text, stops, inside: true);
            return;
        }
        if (i < s.Length && s[i] == '|')
        {
            // A choice: its first, up to an unescaped comma or bar.
            i++;
            bool first = true;
            while (i < s.Length && !(s[i] == '|' && i + 1 < s.Length && s[i + 1] == '}'))
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    if (first)
                    {
                        text.Append(s[i + 1]);
                    }
                    i += 2;
                    continue;
                }
                first &= s[i] != ',';
                if (first)
                {
                    text.Append(s[i]);
                }
                i++;
            }
            i += 2;
            return;
        }
        // ${1} or ${name}: to the brace.
        while (i < s.Length && s[i] != '}')
        {
            i++;
        }
        i++;
    }

    private static int Number(string s, ref int i)
    {
        int n = 0;
        while (i < s.Length && char.IsDigit(s[i]))
        {
            n = (n * 10) + (s[i] - '0');
            i++;
        }
        return n;
    }

    private static void Mark(Dictionary<int, int> stops, int number, int offset) => stops.TryAdd(number, offset);
}
