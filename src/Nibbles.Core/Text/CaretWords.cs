namespace Nibbles.Core.Text;

/// <summary>What the status bar says of the carets: where the one is, or how many there are, and how much is selected.</summary>
public static class CaretWords
{
    /// <param name="line">The caret's line, from one.</param>
    /// <param name="column">Its column, from one.</param>
    /// <param name="carets">How many carets there are.</param>
    /// <param name="selected">The characters selected, by all of them.</param>
    /// <param name="lines">The lines that selecting touches, told where it is more than one.</param>
    public static string Of(int line, int column, int carets, int selected, int lines)
    {
        string place = carets > 1 ? $"{carets} carets" : $"{line}:{column}";
        return selected == 0 ? place
            : lines > 1 && carets == 1 ? $"{place} ({lines} lines, {selected} selected)"
            : $"{place} ({selected} selected)";
    }
}
