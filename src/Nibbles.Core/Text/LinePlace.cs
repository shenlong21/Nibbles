using System.Globalization;

namespace Nibbles.Core.Text;

/// <summary>A place a person types to go to: <c>12</c>, <c>12:5</c> (line and column), <c>:5</c> (a column on the line the
/// caret is on), also with a comma.</summary>
public static class LinePlace
{
    /// <summary>The line and column named, both from one; column one where none is named. Null for anything else. A place
    /// naming only a column, which <see cref="Typed"/> reads, is none here.</summary>
    public static (int Line, int Column)? Of(string? typed) =>
        Typed(typed) is ({ } line, var column) ? (line, column) : null;

    /// <summary>What was typed, as <see cref="Of"/> reads it, and also <c>:5</c>, which names a column only: its line is
    /// null, the one the caret is on. Null for anything that names no place.</summary>
    public static (int? Line, int Column)? Typed(string? typed)
    {
        string[] parts = (typed ?? string.Empty).Split([':', ','], StringSplitOptions.TrimEntries);
        if (parts.Length > 2)
        {
            return null;
        }
        int? line = null;
        if (parts[0].Length > 0 || parts.Length == 1)
        {
            if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int number))
            {
                return null;
            }
            line = Math.Max(1, number);
        }
        int column = 1;
        if (parts.Length == 2 && parts[1].Length > 0)
        {
            if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out column))
            {
                return null;
            }
        }
        else if (line is null)
        {
            // ":" names no column.
            return null;
        }
        return (line, Math.Max(1, column));
    }
}
