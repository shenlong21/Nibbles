using Nibbles.Core.Text;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class LineEditsTests
{
    private const string Text = "alpha\nbeta gamma\r\ndelta";

    [Theory]
    [InlineData(2, true, 2, 3)]      // in the middle of a line: to its end
    [InlineData(2, false, 0, 2)]     // ... and to its start
    [InlineData(5, true, 0, 0)]      // at a line's end: nothing, the break is not taken
    [InlineData(0, false, 0, 0)]     // at a line's start: nothing
    [InlineData(11, true, 11, 5)]    // before a CRLF break: up to it, not into it
    [InlineData(23, true, 0, 0)]     // at the text's end
    [InlineData(21, false, 18, 3)]   // on the last line, after a CRLF break
    public void A_caret_takes_its_line_from_it_to_the_end_or_the_start(int caret, bool toEnd, int start, int length)
    {
        IReadOnlyList<Stretch> found = LineEdits.Along(Text, [(caret, caret)], toEnd);

        Stretch[] expected = length == 0 ? [] : [new Stretch(start, length)];
        Assert.Equal(expected, found);
    }

    [Fact]
    public void A_selection_gives_its_own_stretch_whichever_way_it_was_made()
    {
        Assert.Equal([new Stretch(2, 8)], LineEdits.Along(Text, [(10, 2)], toEnd: true));
        Assert.Equal([new Stretch(2, 8)], LineEdits.Along(Text, [(2, 10)], toEnd: false));
    }

    [Fact]
    public void Each_caret_takes_its_own_line_and_stretches_that_meet_are_one()
    {
        Assert.Equal([new Stretch(1, 4), new Stretch(8, 8)], LineEdits.Along(Text, [(1, 1), (8, 8)], toEnd: true));
        Assert.Equal([new Stretch(1, 4)], LineEdits.Along(Text, [(1, 1), (3, 3)], toEnd: true));
    }

    [Fact]
    public void A_caret_past_the_text_is_held_to_it()
    {
        Assert.Empty(LineEdits.Along("ab", [(99, 99)], toEnd: true));
        Assert.Equal([new Stretch(0, 2)], LineEdits.Along("ab", [(99, 99)], toEnd: false));
    }
}
