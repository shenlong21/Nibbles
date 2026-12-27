using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Nibbles.Core.Preferences;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The design system's options pages (the body of Settings): the pages down the left, a page's rows at the right,
/// a search over them, a row greyed with its reason, and the link that gives a changed row its default back.</summary>
public sealed class OptionPagesTests
{
    private sealed class Kept
    {
        public string Theme { get; set; } = "Dark";

        public string Tabs { get; set; } = "Top";

        public bool Wrap { get; set; }

        public double Column { get; set; } = 80;

        public double Size { get; set; } = 14;

        public bool Trim { get; set; } = true;

        public string? Face { get; set; }
    }

    private static readonly SettingsPages Pages = new(
    [
        new("appearance", "Appearance"),
        new("layout", "Layout", "appearance"),
        new("editor", "Editor"),
        new("saving", "Saving", "editor"),
    ]);

    private static readonly SettingChoice[] Looks = [new("Dark", "Dark"), new("Light", "Light"), new("System", "As the system")];

    private static readonly ChoiceSetting<Kept> Theme = new(nameof(Kept.Theme), s => s.Theme, (s, v) => s.Theme = v, () => Looks,
        new("appearance", "Light or dark", "Which colours the window wears.", "appearance"));

    private static readonly ChoiceSetting<Kept> Tabs = new(nameof(Kept.Tabs), s => s.Tabs, (s, v) => s.Tabs = v,
        () => [new("Top", "Top"), new("Left", "Left")], new("layout", "Editor tabs", null, "tab strip"));

    private static readonly NumberSetting<Kept> Size = new(nameof(Kept.Size), s => s.Size, (s, v) => s.Size = v, 8, 32, 1,
        new("editor", "Font size", null, "zoom text"), unit: "px");

    private static readonly FontSetting<Kept> Face = new(nameof(Kept.Face), s => s.Face, (s, v) => s.Face = v, "As the theme",
        new("editor", "Font", null, "typeface family"));

    private static readonly ToggleSetting<Kept> Wrap = new(nameof(Kept.Wrap), s => s.Wrap, (s, v) => s.Wrap = v,
        new("editor", "Word wrap", "Lines longer than the window continue below.", "soft wrap"));

    private static readonly NumberSetting<Kept> Column = new(nameof(Kept.Column), s => s.Column, (s, v) => s.Column = v, 20, 200, 10,
        new("editor", "Wrap column", null, "line length"), unit: "characters")
    {
        When = new(s => s.Wrap, "while word wrap is off"),
    };

    private static readonly ToggleSetting<Kept> Trim = new(nameof(Kept.Trim), s => s.Trim, (s, v) => s.Trim = v,
        new("saving", "Trim space at line ends", null, "whitespace")
        {
            Over = new(["trim_trailing_whitespace"]),
        });

    private static readonly DeclaredSettings<Kept> Declared = new([Theme, Tabs, Face, Size, Wrap, Column, Trim]);

    private static async Task<(OptionPages<Kept> Options, DialogWindow Dialog, Kept Store)> Open(ThemeVariant? variant = null)
    {
        Kept store = new();
        OptionPages<Kept> options = new(Pages, Declared, store);
        DialogWindow dialog = new("Settings", PopupFrame.Widest, Sizes.DialogTall) { Content = options };
        if (variant is not null)
        {
            dialog.RequestedThemeVariant = variant;
        }
        dialog.Show();
        await Headless.Pass(TimeSpan.FromMilliseconds(150));
        return (options, dialog, store);
    }

    [Fact]
    public Task The_pages_stand_in_a_tree_and_the_chosen_page_shows_its_rows() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        foreach (ThemeVariant variant in new[] { ThemeVariant.Dark, ThemeVariant.Light })
        {
            (OptionPages<Kept> options, DialogWindow dialog, _) = await Open(variant);

            Assert.Equal(["appearance", "layout", "editor", "saving"], options.Listed);
            Assert.Equal("appearance", options.Page);
            Assert.Equal(["Light or dark"], options.Shown);

            options.Show("editor");
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            Assert.Equal(["Font", "Font size", "Word wrap", "Wrap column"], options.Shown);
            Rig.Shot(dialog, $"options-pages-{variant.Key}");
            dialog.Close();
        }
    });

    [Fact]
    public Task A_search_keeps_only_the_matching_rows_and_says_when_none_match() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        (OptionPages<Kept> options, DialogWindow dialog, _) = await Open();

        options.Query = "whitespace";
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Equal(["editor", "saving"], options.Listed);
        Assert.Equal("saving", options.Page);
        Assert.Equal(["Trim space at line ends"], options.Shown);
        Rig.Shot(dialog, "options-search");

        options.Query = "wrap";
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.Equal(["Word wrap", "Wrap column"], options.Shown);

        options.Query = "zzzz";
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.True(options.IsNothing);
        Assert.Empty(options.Listed);
        Assert.Contains(dialog.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "No settings match" && t.IsEffectivelyVisible);
        Rig.Shot(dialog, "options-nothing");

        options.Query = string.Empty;
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.False(options.IsNothing);
        Assert.Equal(4, options.Listed.Count);
        dialog.Close();
    });

    [Fact]
    public Task A_row_another_setting_turns_off_is_greyed_and_says_why_until_it_holds() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        (OptionPages<Kept> options, DialogWindow dialog, Kept store) = await Open();
        options.Show("editor");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        OptionRow column = options.RowOf(Column)!;
        Assert.True(column.IsOff);
        Assert.True(column.Why.IsVisible);
        Assert.Equal("while word wrap is off", column.Why.Text);
        Rig.Shot(dialog, "options-greyed");

        options.RowOf(Wrap)!.Editor.SetCurrentValue(CheckBox.IsCheckedProperty, true);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        Assert.True(store.Wrap);
        Assert.False(column.IsOff);
        Assert.False(column.Why.IsVisible);
        dialog.Close();
    });

    [Fact]
    public Task A_changed_row_offers_its_default_back_and_the_link_puts_it_back() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        (OptionPages<Kept> options, DialogWindow dialog, Kept store) = await Open();
        List<string> said = [];
        options.Changed += setting => said.Add(setting.Member);
        options.Show("editor");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        OptionRow size = options.RowOf(Size)!;
        Assert.False(size.Reset.IsVisible);

        ((NumericUpDown)((StackPanel)size.Editor).Children[0]).Value = 20;
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        Assert.Equal(20, store.Size);
        Assert.True(size.Reset.IsVisible);
        Assert.Equal(OptionRow.ResetWords, size.Reset.Content);
        Rig.Shot(dialog, "options-reset");

        size.Reset.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        Assert.Equal(14, store.Size);
        Assert.False(options.RowOf(Size)!.Reset.IsVisible);
        Assert.Equal(["Size", "Size"], said);
        dialog.Close();
    });

    [Fact]
    public Task A_setting_changed_elsewhere_shows_in_its_row_without_a_change_of_its_own_or_taking_the_keys() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        (OptionPages<Kept> options, DialogWindow dialog, Kept store) = await Open();
        List<string> said = [];
        options.Changed += setting =>
        {
            said.Add(setting.Member);
            // A host that tells the page of every change, its own rows' included.
            options.Follow(setting);
        };
        options.Show("editor");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        options.SearchField.Focus();
        Assert.False(options.RowOf(Column)!.Editor.IsEnabled);

        store.Wrap = true;
        options.Follow(Wrap);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));

        Assert.True(((CheckBox)options.RowOf(Wrap)!.Editor).IsChecked);
        Assert.True(options.RowOf(Wrap)!.Reset.IsVisible);
        Assert.True(options.RowOf(Column)!.Editor.IsEnabled);
        Assert.True(options.SearchField.IsKeyboardFocusWithin);
        Assert.Empty(said);

        // The row that makes a change is not made again under the person's hand.
        Control box = options.RowOf(Wrap)!.Editor;
        ((CheckBox)box).IsChecked = false;
        Assert.Same(box, options.RowOf(Wrap)!.Editor);
        Assert.Equal(["Wrap"], said);

        // Nor is a number the person is in the middle of typing.
        NumericUpDown size = options.RowOf(Size)!.Editor.GetSelfAndVisualDescendants().OfType<NumericUpDown>().Single();
        TextBox typed = size.GetVisualDescendants().OfType<TextBox>().Single();
        typed.Focus();
        typed.SelectAll();
        dialog.KeyTextInput("2");
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        store.Size = 20;
        options.Follow(Size);
        Assert.Equal("2", typed.Text);
        Assert.True(typed.IsKeyboardFocusWithin);

        options.SearchField.Focus();
        options.Follow(Size);
        Assert.Equal(20, options.RowOf(Size)!.Editor.GetSelfAndVisualDescendants().OfType<NumericUpDown>().Single().Value);
        dialog.Close();
    });

    [Fact]
    public Task Opening_at_a_row_chooses_its_page_and_clears_a_search_that_hides_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        (OptionPages<Kept> options, DialogWindow dialog, _) = await Open();
        options.Query = "theme";

        options.Show("saving", Trim);
        await Headless.Pass(TimeSpan.FromMilliseconds(150));

        Assert.Equal(string.Empty, options.Query);
        Assert.Equal("saving", options.Page);
        Assert.Equal(["Trim space at line ends"], options.Shown);

        options.SayOver(Trim.Row!.Over!, ["./.editorconfig sets trim_trailing_whitespace = true for [*]"]);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.True(options.RowOf(Trim)!.SaidOver.IsVisible);
        Rig.Shot(dialog, "options-saving");
        dialog.Close();
    });
}
