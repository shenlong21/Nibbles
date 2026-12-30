using Nibbles.Core.Preferences;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>What each kind of declared setting allows, its default, and its reset.</summary>
public sealed class SettingKindsTests
{
    private sealed class Store
    {
        public bool Wrap { get; set; } = true;

        public double Size { get; set; } = 14;

        public bool SizeChosen { get; set; }

        public double? Own { get; set; }

        public string Tabs { get; set; } = "Top";

        public string? Shell { get; set; }

        public string? Face { get; set; }
    }

    private static readonly ToggleSetting<Store> Wrap = new(nameof(Store.Wrap), s => s.Wrap, (s, v) => s.Wrap = v);

    private static readonly NumberSetting<Store> Size = new(nameof(Store.Size), s => s.Size, (s, v) => s.Size = v, 8, 32, 1);

    // A size is "default" while none is chosen, whatever the number is.
    private static readonly NumberSetting<Store> Chosen = new(nameof(Store.Size), s => s.Size, (s, v) =>
    {
        s.Size = v;
        s.SizeChosen = true;
    }, 8, 32, 1, isDefault: s => !s.SizeChosen, reset: s =>
    {
        s.Size = 14;
        s.SizeChosen = false;
    });

    private static readonly NumberSetting<Store> Following = new(nameof(Store.Own), s => s.Own ?? 14, (s, v) => s.Own = v, 8, 32, 1,
        follows: new("Same as the editor", s => s.Own is not null, s => s.Own = null));

    private static readonly ChoiceSetting<Store> Tabs = new(nameof(Store.Tabs), s => s.Tabs, (s, v) => s.Tabs = v,
        () => [new("Top", "Top"), new("Left", "Left")]);

    private static readonly TextSetting<Store> Shell = new(nameof(Store.Shell), s => s.Shell, (s, v) => s.Shell = v);

    private static readonly FontSetting<Store> Face = new(nameof(Store.Face), s => s.Face, (s, v) => s.Face = v, "As the theme");

    [Fact]
    public void A_setting_reads_and_writes_its_member_and_its_default_is_a_new_objects_value()
    {
        Store store = new();

        Wrap.Set(store, false);

        Assert.False(Wrap.Value(store));
        Assert.True(Wrap.Default);
        Assert.False(Wrap.IsDefault(store));
        Wrap.Reset(store);
        Assert.True(store.Wrap);
        Assert.True(Wrap.IsDefault(store));
    }

    [Theory]
    [InlineData(2, 8)]
    [InlineData(99, 32)]
    [InlineData(20, 20)]
    [InlineData(double.NaN, 14)]
    public void A_number_is_held_between_its_least_and_most(double given, double expected)
    {
        Store store = new() { Size = given };

        Size.Clamp(store);

        Assert.Equal(expected, store.Size);
    }

    [Fact]
    public void A_default_that_is_not_the_new_objects_value_may_be_given_and_is_put_back_by_its_reset()
    {
        Store store = new();
        Assert.True(Chosen.IsDefault(store));

        Chosen.Set(store, 14);
        Assert.False(Chosen.IsDefault(store));

        Chosen.Reset(store);
        Assert.True(Chosen.IsDefault(store));
        Assert.False(store.SizeChosen);
    }

    [Fact]
    public void A_number_that_follows_another_value_is_default_while_unchosen_and_left_unclamped()
    {
        Store store = new();
        Assert.True(Following.IsDefault(store));
        Following.Clamp(store);
        Assert.Null(store.Own);

        Following.Set(store, 99);
        Following.Clamp(store);
        Assert.Equal(32, store.Own);
        Assert.False(Following.IsDefault(store));

        Following.Reset(store);
        Assert.Null(store.Own);
    }

    [Fact]
    public void A_choice_not_in_its_list_goes_back_to_its_default()
    {
        Store store = new() { Tabs = "Sideways" };

        Tabs.Clamp(store);
        Assert.Equal("Top", store.Tabs);

        store.Tabs = "Left";
        Tabs.Clamp(store);
        Assert.Equal("Left", store.Tabs);
        Assert.False(Tabs.IsDefault(store));
    }

    [Fact]
    public void A_blank_text_or_font_is_kept_as_null_and_a_name_is_trimmed()
    {
        Store store = new() { Shell = "  ", Face = " Cascadia Code " };

        Shell.Clamp(store);
        Face.Clamp(store);

        Assert.Null(store.Shell);
        Assert.Equal("Cascadia Code", store.Face);
        Assert.Equal("As the theme", Face.NoneWords);
    }

    [Fact]
    public void A_kept_value_the_list_lacks_is_shown_with_its_own_words_only_while_it_is_kept()
    {
        ChoiceSetting<Store> gone = new(nameof(Store.Tabs), s => s.Tabs, (s, v) => s.Tabs = v,
            () => [new("Top", "Top")], keepsUnknown: true)
        {
            Missing = value => value == "Left" ? "Left (not installed)" : null,
        };
        Store store = new() { Tabs = "Left" };

        Assert.Equal([new("Top", "Top"), new("Left", "Left (not installed)")], gone.Choices(store));
        store.Tabs = "Top";
        Assert.Equal([new SettingChoice("Top", "Top")], gone.Choices(store));
        store.Tabs = "Right";
        Assert.Equal([new SettingChoice("Top", "Top")], gone.Choices(store));
    }

    [Fact]
    public void Loading_a_choice_that_keeps_unknown_values_never_asks_for_its_list()
    {
        ChoiceSetting<Store> unasked = new(nameof(Store.Tabs), s => s.Tabs, (s, v) => s.Tabs = v,
            () => throw new InvalidOperationException("The list was searched for while loading."), keepsUnknown: true);
        Store store = new() { Tabs = "Nothing known" };

        unasked.Clamp(store);

        Assert.Equal("Nothing known", store.Tabs);
    }

    [Fact]
    public void Every_setting_is_declared_once_and_clamped_together()
    {
        DeclaredSettings<Store> declared = new([Wrap, Size, Tabs]);
        Store store = new() { Size = 500, Tabs = "x" };

        declared.Clamp(store);

        Assert.Equal(32, store.Size);
        Assert.Equal("Top", store.Tabs);
        Assert.Same(Tabs, declared.Of(nameof(Store.Tabs)));
        Assert.Null(declared.Of("Nothing"));
        Assert.Throws<ArgumentException>(() => new DeclaredSettings<Store>([Size, Chosen]));
    }

    [Fact]
    public void A_row_says_what_an_editorconfig_may_say_over_it()
    {
        SettingRow row = new("saving", "Trim", "Spaces at the ends of lines go.", "whitespace")
        {
            Over = new(["trim_trailing_whitespace"]),
        };

        Assert.Equal("Spaces at the ends of lines go. An .editorconfig's trim_trailing_whitespace says over this.", row.NoteShown);
    }
}
