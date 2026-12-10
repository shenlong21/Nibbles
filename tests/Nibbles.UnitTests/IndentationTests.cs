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

    [Theory]
    [InlineData(true, 4, IndentSource.Chosen, "Tabs")]
    [InlineData(false, 4, IndentSource.Chosen, "4 spaces")]
    [InlineData(false, 2, IndentSource.File, "2 spaces")]
    [InlineData(false, 4, IndentSource.EditorConfig, "4 spaces, from .editorconfig")]
    [InlineData(true, 4, IndentSource.EditorConfig, "Tabs, from .editorconfig")]
    [InlineData(false, 1, IndentSource.File, "1 space")]
    public void Said_names_the_indentation_and_an_editorconfig_it_came_from(bool tabs, int size, IndentSource from, string expected) =>
        Assert.Equal(expected, Indentation.Said(tabs, size, from));
}
