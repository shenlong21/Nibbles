using Nibbles.Core.State;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class MostRecentTests
{
    private static MostRecent<string> List(int most = 3) => new(most, StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void Use_puts_first_once()
    {
        MostRecent<string> list = List();
        list.Use("a");
        list.Use("b");
        list.Use("A");

        Assert.Equal(["A", "b"], list.Items);
    }

    [Fact]
    public void Holds_at_most_and_drops_the_oldest()
    {
        MostRecent<string> list = List();
        foreach (string item in new[] { "a", "b", "c", "d" })
        {
            list.Use(item);
        }

        Assert.Equal(["d", "c", "b"], list.Items);
    }

    [Fact]
    public void Remove_and_RemoveWhere()
    {
        MostRecent<string> list = List(5);
        foreach (string item in new[] { "a", "b", "c", "bb" })
        {
            list.Use(item);
        }

        Assert.True(list.Remove("C"));
        Assert.False(list.Remove("zz"));
        Assert.Equal(2, list.RemoveWhere(item => item.StartsWith('b')));
        Assert.Equal(["a"], list.Items);
    }

    [Fact]
    public void Replace_keeps_the_place_and_joins_a_twin()
    {
        MostRecent<string> list = List(5);
        foreach (string item in new[] { "c", "b", "a" })
        {
            list.Use(item);
        }

        Assert.True(list.Replace("b", "x"));
        Assert.Equal(["a", "x", "c"], list.Items);
        Assert.True(list.Replace("c", "a"));
        Assert.Equal(["a", "x"], list.Items);
        Assert.False(list.Replace("nope", "y"));
    }

    [Fact]
    public void Append_goes_last_when_new_and_there_is_room()
    {
        MostRecent<string> list = List(2);
        Assert.True(list.Append("a"));
        Assert.False(list.Append("A"));
        Assert.True(list.Append("b"));
        Assert.False(list.Append("c"));

        Assert.Equal(["a", "b"], list.Items);
    }
}
