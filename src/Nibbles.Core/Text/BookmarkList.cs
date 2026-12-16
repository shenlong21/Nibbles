using Nibbles.Core.Files;

namespace Nibbles.Core.Text;

/// <summary>A bookmark: a file and a line (from zero), and the digit (0 to 9) of a numbered one, which no other has.</summary>
public sealed class Bookmark(string path, int line, int? digit = null) : LineMark(path, line)
{
    public int? Digit { get; internal set; } = digit;
}

/// <summary>A bookmark as a folder's session keeps it.</summary>
public sealed record KeptBookmark(string Path, int Line, int? Digit = null);

/// <summary>Lines marked to come back to: Toggle on a line, the numbered ones set and gone to by a digit, and Next and
/// Previous across every file. Where a bookmark is carried is the open file's business (<see cref="LineMarks{T}.Carried"/>).</summary>
public sealed class BookmarkList : LineMarks<Bookmark>
{
    /// <summary>Sets a bookmark on a line, or takes away the one there; true when it was set.</summary>
    public bool Toggle(string path, int line)
    {
        if (At(path, line) is { } there)
        {
            Remove(there);
            return false;
        }
        Add(new Bookmark(path, line));
        return true;
    }

    /// <summary>Sets a digit's bookmark on a line, taking the digit from the line that had it (a plain bookmark there stays,
    /// numbered); on the line that has it, takes that bookmark away. True when the digit was set.</summary>
    public bool ToggleNumbered(string path, int line, int digit)
    {
        Bookmark? there = At(path, line);
        if (there?.Digit == digit)
        {
            Remove(there);
            return false;
        }
        if (Numbered(digit) is { } before)
        {
            Remove(before);
        }
        if (there is null)
        {
            Add(new Bookmark(path, line, digit));
            return true;
        }
        there.Digit = digit;
        Tell([there.Path]);
        return true;
    }

    /// <summary>The bookmark of a digit, or null.</summary>
    public Bookmark? Numbered(int digit) => All.FirstOrDefault(mark => mark.Digit == digit);

    /// <summary>Two on one line become one, and the numbered one stays.</summary>
    protected override bool Keeps(Bookmark older, Bookmark newer) => older.Digit is not null || newer.Digit is null;

    /// <summary>The bookmark after (or before, <paramref name="step"/> below zero) a place in every file's, taken in file then
    /// line order, round past the last; the place need not be a bookmark's, nor <paramref name="path"/> a file with one.</summary>
    public Bookmark? Next(string? path, int line, int step)
    {
        if (All.Count == 0)
        {
            return null;
        }
        List<Bookmark> ordered = [.. All.OrderBy(mark => mark.Path, Paths.Comparer).ThenBy(mark => mark.Line)];
        int Compare(Bookmark mark) => path is null ? 1 : Paths.Same(mark.Path, path) ? mark.Line.CompareTo(line) : Paths.Comparer.Compare(mark.Path, path);
        return step > 0
            ? ordered.FirstOrDefault(mark => Compare(mark) > 0) ?? ordered[0]
            : ordered.LastOrDefault(mark => path is not null && Compare(mark) < 0) ?? ordered[^1];
    }

    /// <summary>Every bookmark as the session keeps it, in the order made.</summary>
    public IReadOnlyList<KeptBookmark> Kept => [.. All.Select(mark => new KeptBookmark(mark.Path, mark.Line, mark.Digit))];

    /// <summary>Sets the bookmarks a session kept after those there are, leaving out a file <paramref name="exists"/> denies and
    /// a line with one already; a digit another bookmark has taken stays that one's, the kept one plain.</summary>
    public void Restore(IEnumerable<KeptBookmark> kept, Func<string, bool> exists)
    {
        List<string> told = [];
        foreach (KeptBookmark one in kept.Where(one => !string.IsNullOrEmpty(one.Path) && exists(one.Path)))
        {
            int? digit = one.Digit is { } d && Numbered(d) is null ? d : null;
            if (Append(new Bookmark(one.Path, Math.Max(0, one.Line), digit)))
            {
                told.Add(one.Path);
            }
        }
        Tell(Distinct(told));
    }
}
