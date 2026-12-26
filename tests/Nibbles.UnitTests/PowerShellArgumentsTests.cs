using Nibbles.Core.Remote;
using Nibbles.Core.Scripts;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class PowerShellArgumentsTests
{
    [Theory]
    [InlineData("", new string[0])]
    [InlineData("  \t ", new string[0])]
    [InlineData(" a \t b ", new[] { "a", "b" })]
    [InlineData("-Name \"John Smith\" -Force", new[] { "-Name", "John Smith", "-Force" })]
    [InlineData("-Path:\"a b\"\\c", new[] { "-Path:a b\\c" })]
    [InlineData("'it''s' \"say \"\"hi\"\"\"", new[] { "it's", "say \"hi\"" })]
    [InlineData("\"\" '' a\"\"b", new[] { "", "", "ab" })]
    [InlineData("\"'\" '\"'", new[] { "'", "\"" })]
    [InlineData("`\" `' `` `$x a` b", new[] { "\"", "'", "`", "$x", "a b" })]
    [InlineData("\"a`\"b\" \"`$x\"", new[] { "a\"b", "$x" })]
    [InlineData("'a`'", new[] { "a`" })]
    [InlineData("`n c:\\x` a`", new[] { "`n", "c:\\x a`" })]
    [InlineData("$env:USERNAME a,b ; | & > ( ) { } @x #y %z \u201Cq r\u201D",
        new[] { "$env:USERNAME", "a,b", ";", "|", "&", ">", "(", ")", "{", "}", "@x", "#y", "%z", "\u201Cq", "r\u201D" })]
    public void A_line_is_split_into_words(string line, string[] words)
    {
        Assert.Null(PowerShellArguments.Check(line));
        Assert.Equal(words, PowerShellArguments.Split(line));
    }

    [Theory]
    [InlineData("\"a", RemoteRun.QuoteWhy)]
    [InlineData("a'", RemoteRun.QuoteWhy)]
    [InlineData("\"a`\"", RemoteRun.QuoteWhy)]
    [InlineData("\"\"\"", RemoteRun.QuoteWhy)]
    [InlineData("a\nb", RemoteRun.LineBreakWhy)]
    [InlineData("'a\rb'", RemoteRun.LineBreakWhy)]
    [InlineData("a`\nb", RemoteRun.LineBreakWhy)]
    [InlineData("a\u0003", RemoteRun.ControlWhy)]
    public void A_line_that_cannot_be_passed_says_why(string line, string why)
    {
        Assert.Equal(why, PowerShellArguments.Check(line));
        Assert.Equal(why, Assert.Throws<ArgumentException>(() => PowerShellArguments.Split(line)).Message);
    }
}
