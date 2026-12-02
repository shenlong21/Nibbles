namespace Nibbles.App;

/// <summary>How large a text may be before the editor stops doing the work that grows with it. Past these the text is shown
/// as plain text: reading a very large file, or a single enormous line, takes far more time and memory than the colours are
/// worth.</summary>
public static class Limits
{
    /// <summary>The most characters a text may have to be coloured by its language's grammar.</summary>
    public const int HighlightedText = 1024 * 1024;

    /// <summary>The longest line a text may have to be coloured: a grammar reads a line whole.</summary>
    public const int HighlightedLine = 10_000;

    /// <summary>How much of the start of a text is read to tell its line endings and indentation.</summary>
    public const int Sample = 64 * 1024;

    /// <summary>The most characters of a language server's note on a completion that are shown beside the list.</summary>
    public const int Hint = 600;

    /// <summary>Whether a text is small enough to be coloured.</summary>
    public static bool Highlights(string text)
    {
        if (text.Length > HighlightedText)
        {
            return false;
        }
        int run = 0;
        foreach (char c in text)
        {
            run = c == '\n' ? 0 : run + 1;
            if (run > HighlightedLine)
            {
                return false;
            }
        }
        return true;
    }
}
