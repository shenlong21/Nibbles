using System.Text;
using Nibbles.Core.Remote;

namespace Nibbles.Core.Scripts;

/// <summary>A line of arguments split into the words a PowerShell script is given after <c>-File</c>. Only quotes and the
/// backtick are read; nothing is evaluated, so <c>$env:USERNAME</c> and <c>a,b</c> arrive as those letters.
/// <list type="bullet">
/// <item>White space outside quotes parts words. A quote may open anywhere in a word, and the word goes on after it.</item>
/// <item><c>'…'</c> is all as written but <c>''</c>, a <c>'</c>. In <c>"…"</c>, <c>""</c> is a <c>"</c>. A quoted nothing
/// alone is an empty word.</item>
/// <item>A backtick outside single quotes, before a quote, a backtick, <c>$</c> or white space, gives that character;
/// before anything else it is a letter.</item>
/// </list></summary>
public static class PowerShellArguments
{
    /// <summary>Why the line cannot be passed (an unclosed quote, a line break or other control character), or null.</summary>
    public static string? Check(string line) => Read(line, []);

    /// <summary>The words of a line.</summary>
    /// <exception cref="ArgumentException">The line is one <see cref="Check"/> refuses.</exception>
    public static IReadOnlyList<string> Split(string line)
    {
        List<string> words = [];
        return Read(line, words) is { } why ? throw new ArgumentException(why) : words;
    }

    private static string? Read(string line, List<string> words)
    {
        StringBuilder word = new();
        // Apart from the word's length: a quoted nothing is a word.
        bool begun = false;
        char quote = default;
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c is '\n' or '\r')
            {
                return RemoteRun.LineBreakWhy;
            }
            if (char.IsControl(c) && c != '\t')
            {
                return RemoteRun.ControlWhy;
            }
            if (quote == default && char.IsWhiteSpace(c))
            {
                if (begun)
                {
                    words.Add(word.ToString());
                    word.Clear();
                    begun = false;
                }
                continue;
            }
            begun = true;
            if (c == '`' && quote != '\'' && i + 1 < line.Length && Escaped(line[i + 1]))
            {
                word.Append(line[++i]);
            }
            else if (quote == default && c is '\'' or '"')
            {
                quote = c;
            }
            else if (c == quote)
            {
                if (i + 1 < line.Length && line[i + 1] == quote)
                {
                    word.Append(line[++i]);
                }
                else
                {
                    quote = default;
                }
            }
            else
            {
                word.Append(c);
            }
        }
        if (quote != default)
        {
            return RemoteRun.QuoteWhy;
        }
        if (begun)
        {
            words.Add(word.ToString());
        }
        return null;
    }

    /// <summary>Whether a backtick before this character stands for it. A line break or other control character is left to
    /// be refused.</summary>
    private static bool Escaped(char c) => c is '\'' or '"' or '`' or '$' or '\t' || (char.IsWhiteSpace(c) && !char.IsControl(c));
}
