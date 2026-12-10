using Nibbles.Core.Text;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class PluralsTests
{
    [Theory]
    [InlineData(0, "0 matches")]
    [InlineData(1, "1 match")]
    [InlineData(2, "2 matches")]
    [InlineData(500, "500 matches")]
    public void Of_says_the_count_with_its_noun(int count, string expected) =>
        Assert.Equal(expected, Plurals.Of(count, "match", "matches"));
}
