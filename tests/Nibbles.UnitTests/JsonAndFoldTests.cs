using Nibbles.Core.Files;
using Nibbles.Core.Lsp;
using Nibbles.Core.Text;
using Xunit;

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

    private static readonly string[] CSharpLines =
    [
        "/// <summary>Does a.</summary>",
        "/// More.",
        "void A()",
        "{",
        "    x();",
        "}",
        "// plain note",
        "// another",
        "int b;",
    ];

    private static LspSymbol Member(string name, int kind, int line) => new(name, kind, new LspPosition(line, 5), 0);

    [Fact]
    public void A_member_declarations_block_is_a_body_and_comment_runs_are_told_apart()
    {
        IReadOnlyList<Fold> folds = Folds.ByIndentation(CSharpLines);

        IReadOnlyList<Fold> found = Folds.Classify(folds, CSharpLines, [Member("A", 6, 2)], null, Languages.Of("a.cs"));

        Assert.Equal(
            [new Fold(1, 2, FoldPart.DocComment), new Fold(4, 5, FoldPart.Body), new Fold(7, 8, FoldPart.Comment)],
            found);
    }

    [Fact]
    public void A_type_declarations_block_stays_code()
    {
        string[] lines = ["class C", "{", "    void A()", "    {", "        x();", "    }", "}"];

        IReadOnlyList<Fold> found = Folds.Classify(Folds.ByIndentation(lines), lines, [Member("C", 5, 0), Member("A", 6, 2)], null, Languages.Of("a.cs"));

        Assert.Equal([new Fold(2, 6, FoldPart.Code), new Fold(4, 5, FoldPart.Body)], found);
    }

    [Fact]
    public void A_comment_ending_above_a_declaration_is_documentation_whatever_it_starts_with()
    {
        string[] lines = ["// helper", "// of A", "[Obsolete]", "void A() { }", "", "// helper", "// of nothing", "int b;"];

        IReadOnlyList<Fold> found = Folds.Classify([], lines, [Member("A", 6, 3)], null, Languages.Of("a.cs"));

        Assert.Equal([new Fold(1, 2, FoldPart.DocComment), new Fold(6, 7, FoldPart.Comment)], found);
    }

    [Fact]
    public void The_comment_a_file_begins_with_is_its_header()
    {
        string[] lines = ["// Licence", "// text", "", "int b;"];

        Assert.Equal([new Fold(1, 2, FoldPart.Header)], Folds.Classify([], lines, [], null, Languages.Of("a.cs")));
    }

    [Fact]
    public void The_servers_comment_ranges_are_taken_in_place_of_reading_the_lines()
    {
        string[] lines = ["x", "/* a", " b", " */", "void M()", "// not a range the server gave", "// of its own"];
        IReadOnlyList<Fold> indentation = [new Fold(2, 4)];

        IReadOnlyList<Fold> found = Folds.Classify(indentation, lines, [Member("M", 6, 4)], [(2, 4)], null);

        Assert.Equal([new Fold(2, 4, FoldPart.DocComment)], found);
    }

    [Fact]
    public void A_powershell_hash_block_over_a_function_is_a_doc_comment_and_a_single_line_folds_nothing()
    {
        string[] lines = ["## Does it", "## more", "function F {", "    1", "}", "# one line", "$x = 1"];

        IReadOnlyList<Fold> found = Folds.Classify(Folds.ByIndentation(lines), lines, null, null, Languages.Of("a.ps1"));

        Assert.Equal([new Fold(1, 2, FoldPart.DocComment), new Fold(3, 4, FoldPart.Code)], found);
    }

    [Fact]
    public void A_language_with_no_comment_marks_has_no_comment_folds()
    {
        string[] lines = ["a", "b"];

        Assert.Empty(Folds.Classify([], lines, null, null, null));
    }

    [Theory]
    [InlineData("a.cs", "///")]
    [InlineData("a.js", "/**")]
    [InlineData("a.ts", "/**")]
    [InlineData("a.ps1", "##")]
    [InlineData("a.psm1", "<#")]
    public void A_language_names_its_doc_comment_marks(string file, string mark) => Assert.Contains(mark, Languages.Of(file)!.DocComment);

    [Fact]
    public void A_language_with_no_doc_comments_has_no_marks() => Assert.Empty(Languages.Of("a.md")!.DocComment);

    [Fact]
    public void ALinesEnclosingBlocksAreOutermostFirst()
    {
        IReadOnlyList<Fold> folds = [new Fold(1, 10), new Fold(2, 5), new Fold(7, 9)];

        Assert.Equal([new Fold(1, 10), new Fold(2, 5)], Folds.Enclosing(folds, 3));
        Assert.Equal([new Fold(1, 10)], Folds.Enclosing(folds, 7));
    }
}
