using System.Text;
using Xunit;
using Nibbles.Core.Text;

namespace Nibbles.UnitTests;

public sealed class LargeTextTests
{
    private static string BigJsonLine()
    {
        StringBuilder text = new("{\"items\":[");
        for (int i = 0; text.Length < LargeText.HugeLine + 1000; i++)
        {
            text.Append(i == 0 ? "" : ",").Append("{\"id\":").Append(i).Append(",\"n\":\"abc\"}");
        }
        return text.Append("]}").ToString();
    }

    [Fact]
    public void ATextWithShortLinesIsLeftAlone()
    {
        const string text = "one\ntwo\r\nthree";
        LargeShape shape = LargeText.Shape(text, json: false, allowComments: false);
        Assert.Equal(LargeMode.None, shape.Mode);
        Assert.Same(text, shape.Text);
    }

    [Fact]
    public void TheLongestLineIsFoundWhereverItIs()
    {
        Assert.Equal(5, LargeText.LongestLine("ab\nabcde\nabc"));
        Assert.Equal(4, LargeText.LongestLine("a\nabcd"));
        Assert.Equal(0, LargeText.LongestLine(string.Empty));
    }

    [Fact]
    public void OneHugeLineOfJsonIsLaidOutInLines()
    {
        string text = BigJsonLine();
        LargeShape shape = LargeText.Shape(text, json: true, allowComments: false);
        Assert.Equal(LargeMode.Formatted, shape.Mode);
        Assert.True(LargeText.LongestLine(shape.Text) < 100);
        Assert.Equal(text.Length - 1 > 0 ? text.Length : 0, shape.LongestLine);
        // Only space changed: with it taken out, the two are the same.
        Assert.Equal(Strip(text), Strip(shape.Text));
    }

    [Fact]
    public void JsonThatIsBrokenIsShownInPieces()
    {
        LargeShape shape = LargeText.Shape(BigJsonLine() + ",,", json: true, allowComments: false);
        Assert.Equal(LargeMode.InPieces, shape.Mode);
    }

    [Fact]
    public void JsonCanBeAskedForInPieces()
    {
        Assert.Equal(LargeMode.InPieces, LargeText.Shape(BigJsonLine(), json: true, allowComments: false, inPieces: true).Mode);
    }

    [Fact]
    public void AnythingElseIsShownInPiecesAndNothingIsLost()
    {
        string line = string.Concat(Enumerable.Repeat("word, ", LargeText.HugeLine / 6 + 10));
        string text = "first\n" + line + "\nlast";
        LargeShape shape = LargeText.Shape(text, json: false, allowComments: false);
        Assert.Equal(LargeMode.InPieces, shape.Mode);
        Assert.True(LargeText.LongestLine(shape.Text) <= LargeText.Piece);
        Assert.Equal(text.Replace("\n", string.Empty), shape.Text.Replace("\n", string.Empty));
        Assert.StartsWith("first\n", shape.Text);
        Assert.EndsWith("\nlast", shape.Text);
    }

    [Fact]
    public void APieceEndsAfterACommaWhereThereIsOneNearTheEnd()
    {
        string text = new string('x', LargeText.Piece - 20) + "," + new string('y', 100);
        string pieces = LargeText.Pieces(text);
        Assert.Equal(new string('x', LargeText.Piece - 20) + ",", pieces.Split('\n')[0]);
    }

    private static string Strip(string text) => string.Concat(text.Where(c => !char.IsWhiteSpace(c)));
}
