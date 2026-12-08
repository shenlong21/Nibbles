using Nibbles.Core.Files;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class ReplaceTests
{
    [Fact]
    public void Words_are_replaced_as_they_are_and_line_breaks_kept() =>
        Assert.Equal(("x$1\r\ny x$1\n\n", 2), Search.Replace("a.b\r\ny a.b\n\n", new SearchQuery("a.b"), "x$1"));

    [Fact]
    public void A_patterns_groups_can_be_named() =>
        Assert.Equal(("b=a", 1), Search.Replace("a=b", new SearchQuery(@"^(\w)=(\w)$", Regex: true), "$2=$1"));

    [Fact]
    public void Whole_words_and_case_hold() =>
        Assert.Equal(("dog cats Cat", 1), Search.Replace("cat cats Cat", new SearchQuery("cat", MatchCase: true, Words: true), "dog"));

    [Fact]
    public void What_matches_nothing_changes_nothing() =>
        Assert.Equal(("ab", 0), Search.Replace("ab", new SearchQuery("x*", Regex: true), "y"));
}
