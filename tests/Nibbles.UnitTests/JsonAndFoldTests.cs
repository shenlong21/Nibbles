using Xunit;
using Nibbles.Core.Text;

namespace Nibbles.UnitTests;

public sealed class JsonAndFoldTests
{
    [Fact]
    public void FormattingChangesOnlyTheSpacing() => Assert.Equal(
        "{\n  \"a\": 1.50e+3,\n  \"b\": [\n    true,\n    null,\n    \"é \\u00e9 {,:}\\\"\"\n  ],\n  \"c\": {},\n  \"d\": []\n}\n",
        Json.Format("{\"a\":1.50e+3,  \"b\":[true,null,\"é \\u00e9 {,:}\\\"\"],\"c\":{ },\"d\":[\n]}\n", "  ", "\n"));

    [Fact]
    public void CommentsStayWhereTheyWereWritten() => Assert.Equal(
        "{\r\n\t// first\r\n\t\"a\": 1, // after a\r\n\t/* before b */\r\n\t\"b\": 2\r\n}",
        Json.Format("{\n// first\n\"a\": 1, // after a\n  /* before b */\n\"b\":2}", "\t", "\r\n"));

    [Fact]
    public void FormattingTwiceChangesNothingMore()
    {
        string once = Json.Format("{\"a\":[1,{\"b\":2}] // end\n}", "  ", "\n");

        Assert.Equal(once, Json.Format(once, "  ", "\n"));
        Assert.Null(Json.Check(once, allowComments: true));
    }

    [Theory]
    [InlineData("{\"a\": 1}", false, 0, 0)]
    [InlineData("", false, 0, 0)]
    [InlineData("{\n  \"é\": 1,\n}", false, 3, 1)]
    [InlineData("{ \"éé\": x }", false, 1, 9)]
    [InlineData("// note\n{}", false, 1, 1)]
    [InlineData("// note\n{}", true, 0, 0)]
    public void ProblemsAreFoundWhereTheyAre(string text, bool comments, int line, int column)
    {
        JsonProblem? problem = Json.Check(text, comments);

        Assert.Equal(line == 0 ? null : (line, column), problem is null ? null : ((int, int)?)(problem.Line, problem.Column));
    }

    [Fact]
    public void IndentedBlocksFoldAndClosingLinesStay() => Assert.Equal(
        [new Fold(1, 4), new Fold(2, 3)],
        Folds.ByIndentation(["function a {", "    if ($x) {", "        'y'", "    }", "}", "", "'end'"]));

    [Fact]
    public void BlankLinesNeitherEndNorTrailABlock() => Assert.Equal(
        [new Fold(1, 4)],
        Folds.ByIndentation(["jobs:", "  a: 1", "", "  b: 2", "", "next: 3"]));

    [Fact]
    public void MarkdownFoldsByHeadingAndCodeBlock() => Assert.Equal(
        [new Fold(1, 8), new Fold(3, 6), new Fold(4, 6), new Fold(7, 8)],
        Folds.ForMarkdown(["# Title", "text", "## One", "```bash", "# not a heading", "```", "## Two", "more", ""]));

    [Fact]
    public void ALinesEnclosingBlocksAreOutermostFirst()
    {
        IReadOnlyList<Fold> folds = [new Fold(1, 10), new Fold(2, 5), new Fold(7, 9)];

        Assert.Equal([new Fold(1, 10), new Fold(2, 5)], Folds.Enclosing(folds, 3));
        Assert.Equal([new Fold(1, 10)], Folds.Enclosing(folds, 7));
    }
}
