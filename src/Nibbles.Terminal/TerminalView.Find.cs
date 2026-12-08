// Adapted from Passenger (https://github.com/Zaneris/passenger), MIT, Copyright (c) 2026 Ted L.
// See THIRD_PARTY_NOTICES.md.
using System.Text;
using Avalonia;
using Avalonia.Media;

namespace Nibbles.Terminal;

/// <summary>Find over the terminal: every match in the scrollback and the screen filled behind its text, the one shown as
/// a selection is and scrolled to, each held by its lines' numbers, so it stays on its text as output streams.</summary>
public sealed partial class TerminalView
{
    private readonly List<Found> matches = [];
    private IBrush searchMatch = Brushes.Transparent;

    /// <summary>Raised by Find in the menu, or its key.</summary>
    public event EventHandler? FindRequested;

    /// <summary>How many matches the last search found.</summary>
    public int MatchCount => matches.Count;

    /// <summary>Which of them is the one shown, from 0; -1 for none.</summary>
    public int CurrentMatch { get; private set; } = -1;

    /// <summary>Finds text, which may run over rows the terminal wrapped, and shows the latest match.</summary>
    public void Search(string needle, bool matchCase)
    {
        matches.Clear();
        CurrentMatch = -1;
        if (session is not null && needle.Length > 0)
        {
            TerminalScreen screen = session.Screen;
            StringComparison comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            long last = screen.ScreenTop + screen.Rows - 1;
            StringBuilder text = new();
            List<(long Line, int Start)> rows = [];
            for (long line = screen.FirstLine; line <= last; line++)
            {
                TerminalLine row = screen.LineAt(line);
                rows.Add((line, text.Length));
                if (row.Wrapped && line < last)
                {
                    // The row was filled to its end, so its trailing spaces are part of the line.
                    text.Append(row.Text().PadRight(row.Cells.Length));
                    continue;
                }
                text.Append(row.Text());
                Collect(screen, text.ToString(), rows, needle, comparison);
                text.Clear();
                rows.Clear();
            }
        }
        Show(matches.Count - 1);
    }

    /// <summary>Shows the match after (1) or before (-1) the one shown, round to the other end.</summary>
    public void StepMatch(int by)
    {
        if (matches.Count > 0)
        {
            Show((CurrentMatch + by + matches.Count) % matches.Count);
        }
    }

    public void ClearSearch()
    {
        matches.Clear();
        CurrentMatch = -1;
        InvalidateVisual();
    }

    private void Collect(TerminalScreen screen, string line, List<(long Line, int Start)> rows, string needle, StringComparison comparison)
    {
        for (int at = line.IndexOf(needle, comparison); at >= 0; at = line.IndexOf(needle, at + needle.Length, comparison))
        {
            (long fromLine, int fromColumn) = PlaceOf(screen, rows, at);
            (long toLine, int toColumn) = PlaceOf(screen, rows, at + needle.Length - 1);
            matches.Add(new Found(fromLine, fromColumn, toLine, toColumn));
        }
    }

    private static (long Line, int Column) PlaceOf(TerminalScreen screen, List<(long Line, int Start)> rows, int offset)
    {
        int row = rows.Count - 1;
        while (row > 0 && rows[row].Start > offset)
        {
            row--;
        }
        return (rows[row].Line, screen.LineAt(rows[row].Line).ColumnOf(offset - rows[row].Start));
    }

    private void Show(int match)
    {
        CurrentMatch = match;
        if (session is not null && match >= 0)
        {
            TerminalScreen screen = session.Screen;
            long line = matches[match].FromLine;
            if (line < TopLine || line >= TopLine + screen.Rows)
            {
                ScrollTo(line - (screen.Rows / 3));
            }
        }
        InvalidateVisual();
    }

    /// <summary>Puts a line at the top, as far as there is text under it.</summary>
    private void ScrollTo(long line) => ScrollLines((int)(TopLine - line));

    /// <summary>The matches' fills on a line drawn at <paramref name="y"/>, behind its text.</summary>
    private void DrawMatches(DrawingContext context, long line, double y, int columns)
    {
        for (int i = 0; i < matches.Count; i++)
        {
            Found match = matches[i];
            if (line < match.FromLine || line > match.ToLine)
            {
                continue;
            }
            int from = line == match.FromLine ? match.FromColumn : 0;
            int to = Math.Min(line == match.ToLine ? match.ToColumn : columns - 1, columns - 1);
            if (to >= from)
            {
                context.FillRectangle(i == CurrentMatch ? selection : searchMatch, new Rect(Pad + (from * cellWidth), y, (to - from + 1) * cellWidth, cellHeight));
            }
        }
    }

    /// <summary>A match by its lines' numbers, from a cell to a cell, both in it.</summary>
    private readonly record struct Found(long FromLine, int FromColumn, long ToLine, int ToColumn);
}
