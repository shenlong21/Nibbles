using Nibbles.Core.SourceControl;
using Passenger.Text;

namespace Nibbles.App.History;

/// <summary>Two texts as the lines of an inline diff, as Git's changes are shown.</summary>
internal static class VersionDiff
{
    /// <summary>The lines of a diff from <paramref name="before"/> to <paramref name="after"/>; none where they do not
    /// differ.</summary>
    public static IReadOnlyList<DiffLine> Of(string before, string after)
    {
        string[] old = LineDiff.Lines(before), now = LineDiff.Lines(after);
        List<DiffLine> lines = [];
        int i = 0, j = 0;
        foreach (DiffHunk hunk in LineDiff.Hunks(old, now))
        {
            Same(hunk.OldStart);
            for (int removed = 0; removed < hunk.OldCount; removed++, i++)
            {
                lines.Add(new DiffLine(DiffKind.Removed, old[i], i + 1, null));
            }
            for (int added = 0; added < hunk.NewCount; added++, j++)
            {
                lines.Add(new DiffLine(DiffKind.Added, now[j], null, j + 1));
            }
        }
        Same(old.Length);
        return lines.TrueForAll(line => line.Kind == DiffKind.Same) ? [] : lines;

        void Same(int to)
        {
            for (; i < to; i++, j++)
            {
                lines.Add(new DiffLine(DiffKind.Same, now[j], i + 1, j + 1));
            }
        }
    }
}
