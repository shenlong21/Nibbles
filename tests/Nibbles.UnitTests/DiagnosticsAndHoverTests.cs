using Xunit;
using Nibbles.Core.Lsp;
using Nibbles.Core.Text;

namespace Nibbles.UnitTests;

public sealed class DiagnosticsAndHoverTests
{
    [Fact]
    public void AJsonMistakeIsUnderlinedToTheEndOfItsLine()
    {
        const string text = "{\n  \"a\": 1,,\n}";
        JsonProblem? problem = Json.Check(text, allowComments: false);
        Assert.NotNull(problem);
        Diagnostic only = Assert.Single(Diagnostics.FromJson(problem, text));
        Assert.Equal(Severity.Error, only.Severity);
        Assert.Equal(problem.Line, only.Line);
        Assert.Equal("  \"a\": 1,,".Length - (problem.Column - 1), only.Length);
    }

    [Fact]
    public void ATextWithNoMistakeHasNoDiagnostics() =>
        Assert.Empty(Diagnostics.FromJson(null, "{}"));

    [Fact]
    public void TheWorstOfSeveralIsTheMostSerious()
    {
        Diagnostic[] all =
        [
            new(1, 1, 1, Severity.Hint, "h"),
            new(2, 1, 1, Severity.Error, "e"),
            new(3, 1, 1, Severity.Warning, "w"),
        ];
        Assert.Equal(Severity.Error, Diagnostics.Worst(all));
        Assert.Null(Diagnostics.Worst([]));
    }

    [Fact]
    public void FencedCodeIsToldApartFromTheProseAroundIt()
    {
        IReadOnlyList<HoverBlock> blocks = HoverMarkdown.Blocks("```powershell\nGet-Item\n```\n\nGets an item.\n\nSecond paragraph.");
        Assert.Collection(blocks,
            code => { Assert.True(code.Code); Assert.Equal("Get-Item", code.Text); Assert.Equal("powershell", code.Language); },
            prose => { Assert.False(prose.Code); Assert.Equal("Gets an item.", prose.Text); },
            prose => Assert.Equal("Second paragraph.", prose.Text));
    }

    [Fact]
    public void AnUnclosedFenceKeepsItsCode()
    {
        HoverBlock only = Assert.Single(HoverMarkdown.Blocks("```\nabc"));
        Assert.True(only.Code);
        Assert.Equal("abc", only.Text);
    }

    [Fact]
    public void PlainTextIsOneBlockAsWritten()
    {
        HoverBlock only = Assert.Single(HoverMarkdown.Blocks("a\n\nb", plain: true));
        Assert.Equal("a\n\nb", only.Text);
    }

    [Fact]
    public void ALineOfProseGivesItsCodeAndStrongRuns()
    {
        IReadOnlyList<HoverSpan> spans = HoverMarkdown.Spans("Use `-Path` and **never** \\* it, see [docs](http://x).");
        Assert.Contains(spans, s => s.Code && s.Text == "-Path");
        Assert.Contains(spans, s => s.Strong && s.Text == "never");
        Assert.Equal("Use -Path and never * it, see docs.", string.Concat(spans.Select(s => s.Text)));
    }

    [Fact]
    public void AHeadingIsStrong()
    {
        HoverBlock only = Assert.Single(HoverMarkdown.Blocks("## Title"));
        Assert.Equal("**Title**", only.Text);
    }
}
