using Xunit;
using Nibbles.Core.Files;

namespace Nibbles.UnitTests;

public sealed class SearchTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-search-").FullName;

    public void Dispose() => Directory.Delete(folder, true);

    [Fact]
    public void CharactersMustAllAppearInOrder()
    {
        Assert.NotNull(Search.Score("src/MainWindow.cs", "mwcs"));
        Assert.Null(Search.Score("src/MainWindow.cs", "wm.x"));
    }

    [Theory]
    [InlineData("gp", "src/GitPanel.cs", "src/Grouping.cs")]
    [InlineData("main", "src/Main.cs", "main/other.cs")]
    [InlineData("tab", "a/Tab.cs", "a/TheAbbey.cs")]
    public void TheNearerNameScoresHigher(string typed, string better, string worse) =>
        Assert.True(Search.Score(better, typed) > Search.Score(worse, typed));

    [Fact]
    public void MatchingLinesAreFoundWithTheirPlace()
    {
        File.WriteAllText(Path.Combine(folder, "a.txt"), "first\r\n  needle here, needle there\r\nNEEDLE\r\n");

        IReadOnlyList<SearchLine> anyCase = Search.InFiles(folder, new SearchQuery("needle"));
        IReadOnlyList<SearchLine> sameCase = Search.InFiles(folder, new SearchQuery("needle", MatchCase: true));

        Assert.Equal([(2, 3), (3, 1)], anyCase.Select(match => (match.Line, match.Column)));
        SearchLine line = Assert.Single(sameCase);
        Assert.Equal("needle here, needle there", line.Text);
        // Every match on the line, where it stands in the line as shown (its indent left off).
        Assert.Equal([new SearchSpan(0, 6), new SearchSpan(13, 6)], line.Spans);
    }

    [Fact]
    public void BinaryFilesAndBuildFoldersAreSkipped()
    {
        File.WriteAllBytes(Path.Combine(folder, "blob.bin"), [(byte)'x', 0, (byte)'x']);
        Directory.CreateDirectory(Path.Combine(folder, "node_modules"));
        File.WriteAllText(Path.Combine(folder, "node_modules", "dep.js"), "x");

        Assert.Empty(Search.InFiles(folder, new SearchQuery("x")));
    }

    [Fact]
    public void WholeWordsAndRegularExpressionsFindWhatTheySay()
    {
        File.WriteAllText(Path.Combine(folder, "b.txt"), "cat catalog\r\nbobcat\r\ncat9 cats\r\n");

        IReadOnlyList<SearchLine> words = Search.InFiles(folder, new SearchQuery("cat", Words: true));
        IReadOnlyList<SearchLine> pattern = Search.InFiles(folder, new SearchQuery(@"cat\d", Regex: true));

        Assert.Equal([1], words.Select(line => line.Line));
        Assert.Equal([new SearchSpan(0, 3)], words[0].Spans);
        SearchLine digit = Assert.Single(pattern);
        Assert.Equal((3, 1, 4), (digit.Line, digit.Column, digit.Length));
    }

    [Fact]
    public void A_pattern_that_does_not_parse_is_refused() =>
        Assert.ThrowsAny<ArgumentException>(() => Search.InFiles(folder, new SearchQuery("(unclosed", Regex: true)));
}
