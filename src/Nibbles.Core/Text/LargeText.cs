using System.Text;
using Nibbles.Core.Files;

namespace Nibbles.Core.Text;

/// <summary>How a text with a very long line is shown.</summary>
public enum LargeMode
{
    /// <summary>As it is: no line is long enough to matter.</summary>
    None,

    /// <summary>A JSON text laid out in lines. Only the space between its parts changed.</summary>
    Formatted,

    /// <summary>Its long lines cut into pieces, to be looked at and not edited or saved.</summary>
    InPieces,
}

/// <summary>A text as it is to be shown, how it was changed to be, and its longest line before that.</summary>
public sealed record LargeShape(string Text, LargeMode Mode, int LongestLine);

/// <summary>What is done with a text whose line is too long for an editor to lay out: it takes about a second and
/// eighty megabytes for every million characters of one line, so one of a few million characters freezes the window.
/// A JSON text is laid out in lines; anything else is cut into pieces, for reading only.</summary>
public static class LargeText
{
    /// <summary>A line longer than this is dealt with.</summary>
    public const int HugeLine = 1_000_000;

    /// <summary>The length of a piece a long line is cut into, at most.</summary>
    public const int Piece = 10_000;

    /// <summary>How far back from the end of a piece a better place to cut is looked for: after a comma, a semicolon or space.</summary>
    private const int Reach = 200;

    public static int LongestLine(string text)
    {
        int longest = 0, run = 0;
        foreach (char c in text)
        {
            if (c == '\n')
            {
                longest = Math.Max(longest, run);
                run = 0;
            }
            else
            {
                run++;
            }
        }
        return Math.Max(longest, run);
    }

    /// <summary>The text as it is to be shown. <paramref name="inPieces"/> asks for the pieces even of JSON.</summary>
    public static LargeShape Shape(string text, bool json, bool allowComments, bool inPieces = false)
    {
        int longest = LongestLine(text);
        if (longest <= HugeLine)
        {
            return new LargeShape(text, LargeMode.None, longest);
        }
        if (json && !inPieces && Json.Check(text, allowComments) is null)
        {
            string newLine = Workspace.LineEndings(text) == "LF" ? "\n" : "\r\n";
            string formatted = Json.Format(text, "  ", newLine);
            if (LongestLine(formatted) <= HugeLine)
            {
                return new LargeShape(formatted, LargeMode.Formatted, longest);
            }
        }
        return new LargeShape(Pieces(text), LargeMode.InPieces, longest);
    }

    /// <summary>Every line cut into pieces of at most <see cref="Piece"/> characters, at a comma, semicolon or space near the
    /// end where there is one. Nothing is lost: the pieces, run together, are the line.</summary>
    public static string Pieces(string text)
    {
        StringBuilder result = new(text.Length + text.Length / Piece + 16);
        int start = 0;
        while (start < text.Length)
        {
            int end = text.IndexOf('\n', start);
            end = end < 0 ? text.Length : end;
            int at = start;
            while (end - at > Piece)
            {
                int cut = at + Piece;
                int better = text.LastIndexOfAny([',', ';', ' ', '\t'], cut - 1, Reach);
                if (better > at)
                {
                    cut = better + 1;
                }
                result.Append(text, at, cut - at).Append('\n');
                at = cut;
            }
            result.Append(text, at, Math.Min(end + 1, text.Length) - at);
            start = end + 1;
        }
        return result.ToString();
    }
}
