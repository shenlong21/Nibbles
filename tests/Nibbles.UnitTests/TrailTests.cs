using Nibbles.Core.State;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class TrailTests
{
    [Fact]
    public void Back_and_forward_walk_what_was_seen()
    {
        Trail<string> trail = new();
        trail.Visit("/");
        trail.Visit("/home");
        trail.Visit("/home/user");

        Assert.True(trail.CanGoBack);
        Assert.False(trail.CanGoForward);
        Assert.True(trail.Back(out string back));
        Assert.Equal("/home", back);
        Assert.True(trail.Back(out back));
        Assert.Equal("/", back);
        Assert.False(trail.CanGoBack);
        Assert.False(trail.Back(out back));
        Assert.Equal("/", back);
        Assert.True(trail.Forward(out string forward));
        Assert.Equal("/home", forward);
        Assert.True(trail.CanGoForward);
    }

    [Fact]
    public void Visiting_something_new_drops_what_lay_ahead()
    {
        Trail<string> trail = new();
        trail.Visit("a");
        trail.Visit("b");
        trail.Visit("c");
        trail.Back(out _);
        trail.Back(out _);
        trail.Visit("d");

        Assert.Equal(["a", "d"], trail.Seen);
        Assert.False(trail.CanGoForward);
    }

    [Fact]
    public void The_same_place_twice_in_a_row_is_held_once()
    {
        Trail<string> trail = new(StringComparer.Ordinal);
        trail.Visit("a");
        trail.Visit("a");
        trail.Visit("b");
        trail.Visit("b");

        Assert.Equal(["a", "b"], trail.Seen);
        trail.Back(out _);
        trail.Visit("a");
        Assert.True(trail.CanGoForward);
    }

    [Fact]
    public void Nothing_seen_goes_nowhere()
    {
        Trail<int> trail = new();

        Assert.False(trail.CanGoBack);
        Assert.False(trail.CanGoForward);
        Assert.False(trail.Back(out _));
        Assert.False(trail.Forward(out _));
        Assert.False(trail.TryGetCurrent(out _));
    }

    [Fact]
    public void The_comparer_says_what_is_the_same()
    {
        Trail<string> trail = new(StringComparer.OrdinalIgnoreCase);
        trail.Visit("/Home");
        trail.Visit("/home");

        Assert.Single(trail.Seen);
        Assert.True(trail.TryGetCurrent(out string current));
        Assert.Equal("/Home", current);
    }
}
