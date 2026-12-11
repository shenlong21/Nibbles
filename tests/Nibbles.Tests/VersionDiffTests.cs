using Nibbles.App.History;
using Nibbles.Core.SourceControl;
using Xunit;

namespace Nibbles.Tests;

public sealed class VersionDiffTests
{
    [Fact]
    public void Texts_that_differ_give_inline_lines_with_both_numbers_where_a_line_is_kept()
    {
        IReadOnlyList<DiffLine> lines = VersionDiff.Of("a\nb\nc\n", "a\nB\nc\nd\n");

        Assert.Equal(
            [
                new DiffLine(DiffKind.Same, "a", 1, 1),
                new DiffLine(DiffKind.Removed, "b", 2, null),
                new DiffLine(DiffKind.Added, "B", null, 2),
                new DiffLine(DiffKind.Same, "c", 3, 3),
                new DiffLine(DiffKind.Added, "d", null, 4),
            ],
            lines);
    }

    [Theory]
    [InlineData("a\nb\n", "a\nb\n")]
    [InlineData("a\r\nb\r\n", "a\nb\n")]
    [InlineData("", "")]
    public void Texts_that_do_not_differ_give_no_lines(string before, string after) => Assert.Empty(VersionDiff.Of(before, after));

    [Fact]
    public void A_text_against_nothing_is_all_added_and_the_reverse_all_removed()
    {
        Assert.All(VersionDiff.Of(string.Empty, "x\ny\n"), line => Assert.Equal(DiffKind.Added, line.Kind));
        Assert.All(VersionDiff.Of("x\ny\n", string.Empty), line => Assert.Equal(DiffKind.Removed, line.Kind));
    }
}
