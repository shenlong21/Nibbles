using Passenger.Text;

namespace Nibbles.Editor;

/// <summary>Lines of one open <see cref="TextDocument"/> carried by its text, each by a key the caller gives it. An anchor
/// stands at a line's first character: text put before it or at its very start pushes it along, so a line broken at its
/// start goes down with its code, and a line removed lands where the removal did. An edit that leaves the anchor inside its
/// line puts it back at the line's start. It knows nothing of what the lines mean.</summary>
public sealed class LineAnchors<T>(TextDocument document) where T : notnull
{
    private readonly List<Held> held = [];

    /// <summary>Carries these lines (from zero) from now on, those carried before let go. A line past the text's end is put on
    /// its last; the keys whose line was so given another are answered with it.</summary>
    public IReadOnlyList<(T Key, int Line)> Set(IEnumerable<(T Key, int Line)> lines)
    {
        Release();
        List<(T, int)> clamped = [];
        TextSnapshot now = document.Snapshot;
        foreach ((T key, int line) in lines)
        {
            int at = Math.Clamp(line, 0, now.LineCount - 1);
            if (at != line)
            {
                clamped.Add((key, at));
            }
            held.Add(new Held(key, at, document.AnchorAt(now.GetLine(at).Start, AnchorGravity.After)));
        }
        return clamped;
    }

    /// <summary>Reads each line from its anchor after an edit, putting it back at its line's start; the keys whose line moved,
    /// with the line they are now on.</summary>
    public IReadOnlyList<(T Key, int Line)> Follow()
    {
        List<(T, int)> moved = [];
        TextSnapshot now = document.Snapshot;
        foreach (Held one in held)
        {
            int offset = one.Anchor.Offset;
            int line = now.GetLineFromOffset(offset);
            int start = now.GetLineStart(line);
            if (start != offset)
            {
                one.Anchor.MoveTo(start);
            }
            if (line != one.Line)
            {
                one.Line = line;
                moved.Add((one.Key, line));
            }
        }
        return moved;
    }

    /// <summary>Lets every line go, as its file closes: they stay where they were last read.</summary>
    public void Release()
    {
        foreach (Held one in held)
        {
            one.Anchor.Remove();
        }
        held.Clear();
    }

    private sealed class Held(T key, int line, Anchor anchor)
    {
        public T Key { get; } = key;

        public int Line { get; set; } = line;

        public Anchor Anchor { get; } = anchor;
    }
}
