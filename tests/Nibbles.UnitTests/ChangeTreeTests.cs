using Nibbles.Core.SourceControl;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class ChangeTreeTests
{
    private static readonly GitStatus Plain = new("main", null, 0, 0, [],
        [new("src/App/b.cs", 'M'), new("src/App/a.cs", 'U'), new("readme.md", 'M'), new("both.txt", '!')]);

    [Fact]
    public void ConflictsStandApartAndNewFilesAreAmongTheChanges()
    {
        IReadOnlyList<ChangeNode> rows = ChangeTree.Of(Plain, byFolder: false, new HashSet<string>());

        Assert.Equal(["Merge Conflicts", "both.txt", "Changes", "readme.md", "a.cs", "b.cs"], rows.Select(row => row.Name));
        Assert.Equal(3, rows[2].Files.Count);
    }

    [Fact]
    public void FoldersHoldingOneFolderAreOneRowAndAClosedRowHidesItsFiles()
    {
        IReadOnlyList<ChangeNode> rows = ChangeTree.Of(Plain, byFolder: true, new HashSet<string>());

        Assert.Equal(["Merge Conflicts", "both.txt", "Changes", "src/App", "a.cs", "b.cs", "readme.md"], rows.Select(row => row.Name));
        Assert.Equal([0, 1, 0, 1, 2, 2, 1], rows.Select(row => row.Depth));

        IReadOnlyList<ChangeNode> folded = ChangeTree.Of(Plain, byFolder: true, new HashSet<string> { rows[3].Key, "Conflicts" });
        Assert.Equal(["Merge Conflicts", "Changes", "src/App", "readme.md"], folded.Select(row => row.Name));
    }

    [Fact]
    public void ADiffInTwoColumnsPairsAChangesLinesAndLeavesTheShorterSideEmpty()
    {
        DiffLine same = new(DiffKind.Same, "a", 1, 1), old = new(DiffKind.Removed, "b", 2, null);
        DiffLine first = new(DiffKind.Added, "B", null, 2), second = new(DiffKind.Added, "C", null, 3);

        (IReadOnlyList<DiffLine?> before, IReadOnlyList<DiffLine?> after) = DiffSides.Of([same, old, first, second]);

        Assert.Equal([same, old, null], before);
        Assert.Equal([same, first, second], after);
    }

    [Fact]
    public void SomethingStagedSplitsTheListIntoStagedAndUnstaged()
    {
        GitStatus status = new("main", null, 0, 0, [new("a.txt", 'M')], [new("b.txt", 'U')]);

        IReadOnlyList<ChangeNode> rows = ChangeTree.Of(status, byFolder: false, new HashSet<string>());

        Assert.Equal(["Staged", "a.txt", "Unstaged", "b.txt"], rows.Select(row => row.Name));
    }
}
