using Nibbles.Core.Theming;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class ToolArrangementTests
{
    private static readonly Dictionary<string, ToolSpot> Theme = new() { ["explorer"] = ToolSpot.RightTop, ["terminal"] = ToolSpot.BottomRight };

    [Fact]
    public void AMoveStandsOverTheThemeAndTheThemeOverTheFirstPlace()
    {
        ToolArrangement arrangement = new();

        Assert.Equal(ToolSpot.RightTop, arrangement.Spot("explorer", Theme, ToolSpot.LeftTop));
        Assert.Equal(ToolSpot.LeftTop, arrangement.Spot("git", Theme, ToolSpot.LeftTop));

        arrangement.Move("explorer", ToolSpot.BottomLeft);

        Assert.Equal(ToolSpot.BottomLeft, arrangement.Spot("explorer", Theme, ToolSpot.LeftTop));
        Assert.Equal(ToolSpot.BottomLeft, arrangement.Over(Theme)["explorer"]);
        Assert.Equal(ToolSpot.BottomRight, arrangement.Over(Theme)["terminal"]);
    }

    [Fact]
    public void AnotherThemeLeavesTheMovesWhereTheyWere()
    {
        ToolArrangement arrangement = new();
        arrangement.Move("explorer", ToolSpot.LeftBottom);
        Dictionary<string, ToolSpot> other = new() { ["explorer"] = ToolSpot.RightBottom, ["git"] = ToolSpot.RightBottom };

        Assert.Equal(ToolSpot.LeftBottom, arrangement.Spot("explorer", other, ToolSpot.LeftTop));
        Assert.Equal(ToolSpot.RightBottom, arrangement.Spot("git", other, ToolSpot.LeftTop));
    }

    [Fact]
    public void ResetBringsBackTheThemesPlaces()
    {
        ToolArrangement arrangement = new();
        arrangement.Move("explorer", ToolSpot.LeftBottom);
        arrangement.Move("terminal", ToolSpot.LeftTop);

        arrangement.Reset();

        Assert.Empty(arrangement.Moved);
        Assert.Equal(ToolSpot.RightTop, arrangement.Spot("explorer", Theme, ToolSpot.LeftTop));
        Assert.Equal(ToolSpot.BottomRight, arrangement.Spot("terminal", Theme, ToolSpot.BottomLeft));
    }

    [Fact]
    public void TheNamesOfWindowsThisVersionLacksAreKept()
    {
        ToolArrangement arrangement = new(new Dictionary<string, ToolSpot> { ["tasks"] = ToolSpot.RightBottom });

        arrangement.Move("explorer", ToolSpot.LeftBottom);

        Assert.Equal(ToolSpot.RightBottom, arrangement.Moved["tasks"]);
        Assert.Equal(ToolSpot.RightBottom, arrangement.Over(Theme)["tasks"]);
        Assert.Equal(2, arrangement.Moved.Count);
    }

    [Fact]
    public void TheMovesGivenAreCopiedNotShared()
    {
        Dictionary<string, ToolSpot> given = new() { ["explorer"] = ToolSpot.LeftBottom };
        ToolArrangement arrangement = new(given);

        arrangement.Move("git", ToolSpot.RightTop);

        Assert.Single(given);
    }
}
