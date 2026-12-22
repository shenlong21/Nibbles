using System.Text;

namespace Nibbles.Core.Remote;

/// <summary>What a line typed or sent to a server's shell needs that is the same for every use: quoting a word.</summary>
public static class PosixShell
{
    /// <summary>Text in single quotes, one word to any login shell (sh, csh and fish), whatever it holds. A <c>'</c> and a
    /// <c>\</c> stand outside the quotes, each after a backslash: inside them fish reads <c>\'</c> and <c>\\</c> as escapes, so
    /// a name with a backslash left there could end the word early and run what follows it.</summary>
    public static string Quote(string text)
    {
        StringBuilder word = new("'");
        foreach (char c in text)
        {
            if (c is '\'' or '\\')
            {
                word.Append("'\\").Append(c).Append('\'');
            }
            else
            {
                word.Append(c);
            }
        }
        return word.Append('\'').ToString();
    }
}
