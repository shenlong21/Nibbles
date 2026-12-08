namespace Nibbles.Core.SourceControl;

/// <summary>An inline diff laid out as two columns: the lines before at the left and after at the right, row by row. Where
/// one side of a change has fewer lines than the other, its rows are empty (null).</summary>
public static class DiffSides
{
    public static (IReadOnlyList<DiffLine?> Before, IReadOnlyList<DiffLine?> After) Of(IReadOnlyList<DiffLine> lines)
    {
        List<DiffLine?> before = [], after = [];
        List<DiffLine> removed = [], added = [];
        foreach (DiffLine line in lines)
        {
            switch (line.Kind)
            {
                case DiffKind.Removed:
                    removed.Add(line);
                    break;
                case DiffKind.Added:
                    added.Add(line);
                    break;
                default:
                    Pair();
                    before.Add(line);
                    after.Add(line);
                    break;
            }
        }
        Pair();
        return (before, after);

        // A change's lines, side by side from the top.
        void Pair()
        {
            for (int i = 0; i < Math.Max(removed.Count, added.Count); i++)
            {
                before.Add(i < removed.Count ? removed[i] : null);
                after.Add(i < added.Count ? added[i] : null);
            }
            removed.Clear();
            added.Clear();
        }
    }
}
