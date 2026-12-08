using System.Text;

namespace Nibbles.Core.Text;

/// <summary>Rewrites how lines are indented. Only the space and tabs at the start of a line change: a tab inside a line may
/// mean something.</summary>
public static class Indentation
{
    /// <summary>The text with each line's indentation written in tabs, or in spaces, keeping how far in it stands, where a
    /// tab reaches the next multiple of <paramref name="size"/>. Spaces left over from the last tab stay spaces.</summary>
    public static string Convert(string text, bool toTabs, int size)
    {
        StringBuilder result = new(text.Length);
        int at = 0;
        while (at < text.Length)
        {
            int column = 0;
            for (; at < text.Length && text[at] is ' ' or '\t'; at++)
            {
                column = text[at] == ' ' ? column + 1 : (column / size + 1) * size;
            }
            if (toTabs)
            {
                result.Append('\t', column / size).Append(' ', column % size);
            }
            else
            {
                result.Append(' ', column);
            }
            // The rest of the line, with its ending.
            int end = text.IndexOfAny(['\r', '\n'], at);
            end = end < 0 ? text.Length : end;
            if (end < text.Length)
            {
                // This line's own ending alone: an empty line after it is a line of its own.
                end += text[end] == '\r' && end + 1 < text.Length && text[end + 1] == '\n' ? 2 : 1;
            }
            result.Append(text, at, end - at);
            at = end;
        }
        return result.ToString();
    }
}
