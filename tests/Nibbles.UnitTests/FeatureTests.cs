using Nibbles.Core.Features;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class FeatureTests
{
    [Fact]
    public void A_feature_goes_off_with_the_one_it_is_a_part_of_and_comes_back_as_it_was()
    {
        Feature whole = new("Whole");
        Feature part = new("Part", whole);
        Feature piece = new("Piece", part);
        Feature other = new("Other", whole);
        Assert.True(piece.IsOn, "a feature is on until it is turned off");

        int pieceTold = 0, otherTold = 0;
        piece.Changed += () => pieceTold++;
        other.Changed += () => otherTold++;

        other.Turn(false);
        whole.Turn(false);
        Assert.Equal(1, pieceTold);
        Assert.Equal(1, otherTold); // Off by its own switch already, so its whole changed nothing for it.
        Assert.False(part.IsOn);
        Assert.False(piece.IsOn, "a part of a part goes off too");

        // Each keeps its own switch while the whole is off.
        whole.Turn(true);
        Assert.True(piece.IsOn);
        Assert.False(other.IsOn);

        part.Turn(false);
        Assert.False(piece.IsOn);
        Assert.True(whole.IsOn, "a part does not turn off the whole");
    }
}
