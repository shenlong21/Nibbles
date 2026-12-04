using Nibbles.Core.Lsp;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class SnippetsTests
{
    [Theory]
    [InlineData("plain", "plain", 5)]
    [InlineData("\"name\": \"$1\"", "\"name\": \"\"", 9)]
    [InlineData("\"kind\": ${1:\"small\"}", "\"kind\": \"small\"", 8)]
    [InlineData("a$0b$1c", "abc", 2)]
    [InlineData("a$0b", "ab", 1)]
    [InlineData("${1:outer ${2:inner}} end", "outer inner end", 0)]
    [InlineData("${1|yes,no|}", "yes", 0)]
    [InlineData(@"cost \$5 \} \\", @"cost $5 } \", 11)]
    [InlineData("${TM_FILENAME:file}.$TM_X", "file.", 5)]
    public void A_snippet_reads_as_its_plain_text_with_the_caret_at_its_first_stop(string snippet, string text, int caret)
    {
        PlainSnippet plain = Snippets.Plain(snippet);
        Assert.Equal(text, plain.Text);
        Assert.Equal(caret, plain.Caret);
    }
}
