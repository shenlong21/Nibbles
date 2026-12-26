using Nibbles.Core.Text;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class CaretWordsTests
{
    [Theory]
    [InlineData(1, 0, 0, "12:5")]
    [InlineData(1, 7, 1, "12:5 (7 selected)")]
    [InlineData(1, 90, 3, "12:5 (3 lines, 90 selected)")]
    [InlineData(3, 0, 0, "3 carets")]
    [InlineData(3, 12, 3, "3 carets (12 selected)")]
    public void Where_the_caret_is_and_how_much_is_selected(int carets, int selected, int lines, string said) =>
        Assert.Equal(said, CaretWords.Of(12, 5, carets, selected, lines));
}
