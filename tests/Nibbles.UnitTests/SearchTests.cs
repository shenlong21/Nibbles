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

        IReadOnlyList<TextMatch> anyCase = Search.InFiles(folder, "needle", matchCase: false);
        IReadOnlyList<TextMatch> sameCase = Search.InFiles(folder, "needle", matchCase: true);

        Assert.Equal([(2, 3), (3, 1)], anyCase.Select(match => (match.Line, match.Column)));
        Assert.Equal("needle here, needle there", Assert.Single(sameCase).Preview);
    }

    [Fact]
    public void BinaryFilesAndBuildFoldersAreSkipped()
    {
        File.WriteAllBytes(Path.Combine(folder, "blob.bin"), [(byte)'x', 0, (byte)'x']);
        Directory.CreateDirectory(Path.Combine(folder, "node_modules"));
        File.WriteAllText(Path.Combine(folder, "node_modules", "dep.js"), "x");

        Assert.Empty(Search.InFiles(folder, "x", matchCase: false));
    }
}
