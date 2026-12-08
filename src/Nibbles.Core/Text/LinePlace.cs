using System.Globalization;

namespace Nibbles.Core.Text;

/// <summary>A place a person types to go to: <c>12</c>, <c>12:5</c> (line and column), also with a comma.</summary>
public static class LinePlace
{
    /// <summary>The line and column named, both from one; column one where none is named. Null for anything else.</summary>
    public static (int Line, int Column)? Of(string? typed)
    {
        string[] parts = (typed ?? string.Empty).Split([':', ','], StringSplitOptions.TrimEntries);
        if (parts.Length > 2 || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int line))
        {
            return null;
        }
        int column = 1;
        if (parts.Length == 2 && parts[1].Length > 0 && !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out column))
        {
            return null;
        }
        return (Math.Max(1, line), Math.Max(1, column));
    }
}
