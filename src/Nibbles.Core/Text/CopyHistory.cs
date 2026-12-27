using Nibbles.Core.State;

namespace Nibbles.Core.Text;

/// <summary>One copy: its text, and whether it was whole lines (a copy of a line with nothing selected), which a paste
/// puts in above the caret's line.</summary>
public sealed record Copied(string Text, bool WholeLines);

/// <summary>What the window copied lately, the newest first, each text once. Held in memory only: a copy may be a password or
/// a key, so it has no <c>Kept</c> and is never written.</summary>
public sealed class CopyHistory() : MostRecent<Copied>(MostKept, new ByText())
{
    /// <summary>The most copies held.</summary>
    public const int MostKept = 100;

    /// <summary>Puts a copy first; nothing for an empty text.</summary>
    public void Remember(string text, bool wholeLines)
    {
        if (!string.IsNullOrEmpty(text))
        {
            Use(new Copied(text, wholeLines));
        }
    }

    /// <summary>The copies to offer: the clipboard's own text comes first where another program put it there (no copy holds
    /// it), and is kept as a copy. One of the <paramref name="secrets"/> (passwords a window put there out of the history) is
    /// never taken in.</summary>
    public IReadOnlyList<Copied> Offered(string? clipboard, IReadOnlyList<string>? secrets = null)
    {
        if (!string.IsNullOrEmpty(clipboard) && secrets?.Contains(clipboard, StringComparer.Ordinal) != true && !Items.Any(held => string.Equals(held.Text, clipboard, StringComparison.Ordinal)))
        {
            Remember(clipboard, false);
        }
        return Items;
    }

    /// <summary>A text's first line, as a row shows it.</summary>
    public static string FirstLine(string text)
    {
        int end = text.AsSpan().IndexOfAny('\r', '\n');
        return end < 0 ? text : text[..end];
    }

    /// <summary>How many lines follow the first; the line break at the very end ends a line and starts none.</summary>
    public static int MoreLines(string text)
    {
        int lines = 1;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] is '\r' or '\n')
            {
                if (text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }
                if (i + 1 < text.Length)
                {
                    lines++;
                }
            }
        }
        return lines - 1;
    }

    private sealed class ByText : IEqualityComparer<Copied>
    {
        public bool Equals(Copied? one, Copied? other) => string.Equals(one?.Text, other?.Text, StringComparison.Ordinal);

        public int GetHashCode(Copied copy) => StringComparer.Ordinal.GetHashCode(copy.Text);
    }
}
