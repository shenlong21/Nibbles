using Nibbles.Core.Text;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class IndentationTests
{
    [Theory]
    [InlineData("    a\n\n        b", true, 4, "\ta\n\n\t\tb")]
    [InlineData("\ta\r\n\t\tb\r\n", false, 2, "  a\r\n    b\r\n")]
    // What is left over from the last tab stays, and a tab inside a line is not indentation.
    [InlineData("      a\tb", true, 4, "\t  a\tb")]
    [InlineData("  \tc", false, 4, "    c")]
    public void Only_the_start_of_each_line_is_rewritten(string text, bool toTabs, int size, string expected) =>
        Assert.Equal(expected, Indentation.Convert(text, toTabs, size));
}
