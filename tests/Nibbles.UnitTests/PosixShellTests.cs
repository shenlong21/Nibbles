using Nibbles.Core.Remote;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class PosixShellTests
{
    [Theory]
    [InlineData("a b", "'a b'")]
    [InlineData("it's", "'it'\\''s'")]
    [InlineData("$HOME `x`", "'$HOME `x`'")]
    [InlineData("-rf *", "'-rf *'")]
    [InlineData("", "''")]
    public void Quote_wraps_in_single_quotes_and_escapes_a_quote(string text, string quoted) =>
        Assert.Equal(quoted, PosixShell.Quote(text));
}
