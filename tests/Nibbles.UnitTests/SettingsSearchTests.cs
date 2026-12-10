using Nibbles.Core.Preferences;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>What a search of Settings keeps (the pages with a row that matches, those above them, and only the matching rows).</summary>
public sealed class SettingsSearchTests
{
    private sealed class Kept
    {
        public bool Wrap { get; set; }

        public bool Trim { get; set; }

        public bool Contrast { get; set; }

        public double Size { get; set; } = 14;
    }

    private static readonly SettingsPages Pages = new(
    [
        new("appearance", "Appearance"),
        new("layout", "Layout", "appearance"),
        new("editor", "Editor"),
        new("saving", "Saving", "editor"),
        new("terminal", "Terminal"),
    ]);

    private static readonly Setting<Kept> Wrap = new ToggleSetting<Kept>(nameof(Kept.Wrap), s => s.Wrap, (s, v) => s.Wrap = v,
        new("editor", "Word wrap", "Lines longer than the window continue below.", "soft wrap"));

    private static readonly Setting<Kept> Trim = new ToggleSetting<Kept>(nameof(Kept.Trim), s => s.Trim, (s, v) => s.Trim = v,
        new("saving", "Trim space at line ends", null, "whitespace"));

    private static readonly Setting<Kept> Contrast = new ToggleSetting<Kept>(nameof(Kept.Contrast), s => s.Contrast, (s, v) => s.Contrast = v,
        new("layout", "Tool window buttons", null, "stripe"));

    private static readonly Setting<Kept> Hidden = new NumberSetting<Kept>(nameof(Kept.Size), s => s.Size, (s, v) => s.Size = v, 8, 32, 1);

    private static readonly Setting<Kept>[] All = [Wrap, Trim, Contrast, Hidden];

    private static SettingsKept<Kept> Keep(string? query) => SettingsSearch.Keep(Pages, All, query);

    [Fact]
    public void Nothing_typed_keeps_every_page_and_every_row_that_has_one()
    {
        SettingsKept<Kept> kept = Keep("  ");

        Assert.False(kept.Nothing);
        Assert.Equal(["appearance", "layout", "editor", "saving", "terminal"], Pages.All.Select(p => p.Id).Where(kept.Pages.Contains));
        Assert.Equal([Wrap, Trim, Contrast], kept.Settings);
    }

    [Theory]
    [InlineData("wrap", "Word wrap")]
    [InlineData("WRAP", "Word wrap")]
    [InlineData("continue below", "Word wrap")]
    [InlineData("soft", "Word wrap")]
    [InlineData("trim", "Trim space at line ends")]
    public void A_row_is_kept_by_its_label_its_note_or_its_search_words(string typed, string label)
    {
        SettingsKept<Kept> kept = Keep(typed);

        Assert.Equal(label, Assert.Single(kept.Settings).Row!.Label);
    }

    [Fact]
    public void A_row_must_match_every_word_typed()
    {
        Assert.True(Keep("word nothing").Nothing);
        Assert.Single(Keep("word wrap").Settings);
    }

    [Fact]
    public void The_pages_above_a_kept_row_are_kept_with_it_and_no_others()
    {
        SettingsKept<Kept> kept = Keep("trim");

        Assert.Equal(["editor", "saving"], Pages.All.Select(p => p.Id).Where(kept.Pages.Contains));
        Assert.Equal("saving", kept.First(Pages));
    }

    [Fact]
    public void A_page_name_that_matches_keeps_all_its_rows()
    {
        SettingsKept<Kept> kept = Keep("appearance");

        Assert.Equal([Contrast], kept.Settings);
        Assert.Contains("appearance", kept.Pages);
        Assert.Contains("layout", kept.Pages);
    }

    [Fact]
    public void A_page_path_matches_too()
    {
        Assert.Equal([Trim], Keep("editor saving").Settings);
    }

    [Fact]
    public void Where_no_row_matches_the_search_says_nothing_is_kept()
    {
        SettingsKept<Kept> kept = Keep("zzz");

        Assert.True(kept.Nothing);
        Assert.Empty(kept.Pages);
        Assert.Empty(kept.Settings);
        Assert.Null(kept.First(Pages));
    }

    [Fact]
    public void A_setting_with_no_row_is_never_shown()
    {
        Assert.DoesNotContain(Hidden, Keep("size").Settings);
    }

    [Fact]
    public void The_first_kept_page_is_the_first_with_a_row_in_the_trees_order()
    {
        Assert.Equal("layout", Keep(null).First(Pages));
    }

    [Fact]
    public void A_page_with_no_row_is_kept_where_its_path_matches()
    {
        SettingsKept<Kept> kept = Keep("terminal");

        Assert.Contains("terminal", kept.Pages);
        Assert.Empty(kept.Settings);
        Assert.False(kept.Nothing);
    }

    [Fact]
    public void The_tree_names_a_pages_path_and_depth()
    {
        Assert.Equal("Editor › Saving", Pages.PathOf("saving"));
        Assert.Equal(1, Pages.Depth("saving"));
        Assert.Equal(["appearance", "layout", "editor", "saving", "terminal"], Pages.Tree().Select(p => p.Page.Id));
        Assert.Equal(["layout"], Pages.Under("appearance").Select(p => p.Id));
    }

    [Fact]
    public void A_page_under_a_page_that_is_not_there_is_refused()
    {
        Assert.Throws<ArgumentException>(() => new SettingsPages([new("a", "A", "missing")]));
        Assert.Throws<ArgumentException>(() => new SettingsPages([new("a", "A"), new("a", "Again")]));
    }
}
