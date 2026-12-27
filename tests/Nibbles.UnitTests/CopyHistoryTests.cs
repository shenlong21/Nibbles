using Nibbles.Core.Text;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class CopyHistoryTests
{
    [Fact]
    public void Newest_first_once()
    {
        CopyHistory history = new();
        history.Remember("one", false);
        history.Remember("two", false);
        history.Remember("one", false);
        history.Remember("", false);

        Assert.Equal(["one", "two"], history.Items.Select(copy => copy.Text));
    }

    [Fact]
    public void At_most_100()
    {
        CopyHistory history = new();
        for (int i = 0; i < 130; i++)
        {
            history.Remember($"copy {i}", false);
        }

        Assert.Equal(100, history.Items.Count);
        Assert.Equal("copy 129", history.Items[0].Text);
        Assert.Equal("copy 30", history.Items[^1].Text);
    }

    [Fact]
    public void Keeps_whole_lines()
    {
        CopyHistory history = new();
        history.Remember("a line\n", true);
        history.Remember("words", false);
        Assert.True(history.Items[1].WholeLines);
        Assert.False(history.Items[0].WholeLines);

        history.Remember("a line\n", false);
        Assert.False(history.Items[0].WholeLines);
        Assert.Equal(2, history.Items.Count);
    }

    [Fact]
    public void Texts_differing_by_case_are_two()
    {
        CopyHistory history = new();
        history.Remember("Abc", false);
        history.Remember("abc", false);

        Assert.Equal(2, history.Items.Count);
    }

    [Fact]
    public void Offered_puts_a_foreign_clipboard_first()
    {
        CopyHistory history = new();
        history.Remember("mine", false);

        IReadOnlyList<Copied> offered = history.Offered("theirs");

        Assert.Equal(["theirs", "mine"], offered.Select(copy => copy.Text));
        Assert.False(offered[0].WholeLines);
    }

    [Fact]
    public void Offered_does_not_double_our_own()
    {
        CopyHistory history = new();
        history.Remember("mine", true);

        Assert.Equal(["mine"], history.Offered("mine").Select(copy => copy.Text));
        Assert.True(history.Items[0].WholeLines);
        Assert.Single(history.Offered(null));
        Assert.Single(history.Offered(""));
    }

    [Fact]
    public void Offered_never_takes_in_the_secret_the_window_put_there()
    {
        CopyHistory history = new();
        history.Remember("mine", false);

        Assert.Equal(["mine"], history.Offered("hunter2", ["older", "hunter2"]).Select(copy => copy.Text));
        Assert.Equal(["mine"], history.Items.Select(copy => copy.Text));
        // Another text on the clipboard is still taken in, and no secret withholds nothing.
        Assert.Equal(["theirs", "mine"], history.Offered("theirs", ["hunter2"]).Select(copy => copy.Text));
        Assert.Equal(["hunter2", "theirs", "mine"], history.Offered("hunter2").Select(copy => copy.Text));
    }

    [Theory]
    [InlineData("one", "one", 0)]
    [InlineData("one\ntwo", "one", 1)]
    [InlineData("one\r\ntwo\r\nthree", "one", 2)]
    [InlineData("one\n", "one", 0)]
    [InlineData("one\r\n\r\n", "one", 1)]
    [InlineData("\nb", "", 1)]
    [InlineData("a\rb", "a", 1)]
    public void FirstLine_and_MoreLines(string text, string first, int more)
    {
        Assert.Equal(first, CopyHistory.FirstLine(text));
        Assert.Equal(more, CopyHistory.MoreLines(text));
    }
}
