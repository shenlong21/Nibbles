using Nibbles.Core.Remote;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class PosixShellTests
{
    [Theory]
    [InlineData("a b", "'a b'")]
    [InlineData("it's", "'it'\\''s'")]
    [InlineData("$HOME `x`", "'$HOME `x`'")]
    [InlineData("-rf *", "'-rf *'")]
    [InlineData("a\\b", "'a'\\\\'b'")]
    [InlineData("", "''")]
    public void Quote_wraps_in_single_quotes_and_escapes_a_quote_and_a_backslash(string text, string quoted) =>
        Assert.Equal(quoted, PosixShell.Quote(text));

    // Found in review (F1): fish reads \' and \\ inside single quotes as escapes, so a name with a backslash ended the word early.
    [Theory]
    [InlineData("a\\';id>p;#")]
    [InlineData("a\\")]
    [InlineData("\\\\'")]
    [InlineData("it's \\n \\\\' x")]
    public void A_quoted_word_is_one_word_to_sh_and_to_fish(string text)
    {
        Assert.Equal(text, Read(PosixShell.Quote(text), fish: false));
        Assert.Equal(text, Read(PosixShell.Quote(text), fish: true));
    }

    /// <summary>The one word a shell reads, or null where the line is more than a word (or never ends its quote).</summary>
    private static string? Read(string line, bool fish)
    {
        System.Text.StringBuilder word = new();
        bool quoted = false;
        for (int at = 0; at < line.Length; at++)
        {
            char c = line[at];
            bool escapes = c == '\\' && at + 1 < line.Length && (!quoted || (fish && line[at + 1] is '\'' or '\\'));
            if (escapes)
            {
                word.Append(line[++at]);
            }
            else if (c == '\'')
            {
                quoted = !quoted;
            }
            else if (!quoted && c is ' ' or ';' or '>' or '#')
            {
                return null;
            }
            else
            {
                word.Append(c);
            }
        }
        return quoted ? null : word.ToString();
    }
}
